using System;
using System.Linq;
using System.Collections.Generic;

partial class Parser {
    class Box {
        public int start,data,end;
        public string type;
    }
    IEnumerable<Box> ListBoxes(int p,int limit){
        while(p<limit){
            int n=Read(p,4),h=8;
            if(n==1){n=Read(p+8,8);h=16;}
            else if(n==0)n=limit-p;
            Check(n>=h && n<=limit-p);
            yield return new Box{start=p,data=p+h,end=p+n,type=S(p+4,4)};
            p+=n;
        }
    }
    byte[] Boxes(string kind){
        bool image=false;
        foreach(var box in ListBoxes(0,b.Length)){
            string t=box.type;
            if(t=="jp2c"||t=="jxlc"||t=="jxlp")image=true;
            if(t=="brob" && S(box.data,4)!="Exif" && S(box.data,4)!="xml "){Copy(box.start,box.end);continue;}
            if(!new[]{"Exif","xml ","uuid","uinf","asoc","jumb","brob","free"}.Contains(t))Copy(box.start,box.end);
        }
        Check(image);return output.ToArray();
    }
    // Treat item locations as absolute. Compact metadata tables inside meta,
    // pad the remainder with a free box and never shift the media payload.
    byte[] Heif(){
        var top=ListBoxes(0,b.Length).ToList();
        Check(!top.Any(x=>x.type=="moov"));
        var meta=top.Single(x=>x.type=="meta");
        var children=ListBoxes(meta.data+4,meta.end).ToList();
        var info=children.Single(x=>x.type=="iinf");
        var loc=children.Single(x=>x.type=="iloc");
        var remove=new HashSet<int>();
        var edits=new Dictionary<int,byte[]>();
        int cw=b[info.data]==0?2:4;
        int first=info.data+4+cw;
        var entries=ListBoxes(first,info.end).ToList();
        Check(entries.Count==Read(info.data+4,cw));
        var keep=new List<Tuple<int,int>>();
        foreach(var e in entries){
            int v=b[e.data];Check(e.type=="infe" && (v==2||v==3));
            int w=v==2?2:4,id=Read(e.data+4,w);
            string t=S(e.data+6+w,4);
            if(t=="Exif"||t=="mime"||t=="uri ")remove.Add(id);
            else keep.Add(Tuple.Create(e.start,e.end));
        }
        edits[info.start]=Rebuild(info,first,keep,cw);
        int ver=b[loc.data];Check(ver<=2);
        int ow=b[loc.data+4]>>4,lw=b[loc.data+4]&15,bw=b[loc.data+5]>>4,iw=ver==0?0:b[loc.data+5]&15;
        int width=ver==2?4:2,p=loc.data+6;
        int count=Read(p,width);p+=width;first=p;
        keep.Clear();
        var spans=new List<Tuple<int,int,bool>>();
        var found=new HashSet<int>();
        for(int j=0;j<count;j++){
            int a=p,id=Read(p,width);p+=width;
            int method=0;
            if(ver!=0){method=Read(p,2);p+=2;}
            Check(Read(p,2)==0 && method<=1);p+=2;
            int offset=Read(p,bw);p+=bw;
            int k=Read(p,2);p+=2;
            bool drop=remove.Contains(id);
            if(drop){Check(method==0 && k>0);found.Add(id);}
            for(int z=0;z<k;z++){
                p+=iw;
                int start=checked(offset+Read(p,ow));p+=ow;
                int size=Read(p,lw);p+=lw;
                if(method==0){
                    Check(size>0 && top.Any(x=>x.type=="mdat" && start>=x.data && start<=x.end-size));
                    spans.Add(Tuple.Create(start,start+size,drop));
                }
            }
            Check(p<=loc.end);
            if(!drop)keep.Add(Tuple.Create(a,p));
        }
        Check(p==loc.end && found.SetEquals(remove));
        edits[loc.start]=Rebuild(loc,first,keep,width);
        foreach(var refs in children.Where(x=>x.type=="iref")){
            int w=b[refs.data]==0?2:4;
            keep.Clear();
            foreach(var e in ListBoxes(refs.data+4,refs.end)){
                if(remove.Contains(Read(e.data,w)))continue;
                int n=Read(e.data+w,2);
                for(int j=0;j<n;j++)Check(!remove.Contains(Read(e.data+w+2+j*w,w)));
                keep.Add(Tuple.Create(e.start,e.end));
            }
            edits[refs.start]=Rebuild(refs,refs.data+4,keep,0);
        }
        int last=0; bool previous=false;
        foreach(var span in spans.OrderBy(x=>x.Item1)){
            Check(span.Item1>=last || previous==span.Item3); previous=span.Item3; last=Math.Max(last,span.Item2);
            if(span.Item3)Array.Clear(b,span.Item1,span.Item2-span.Item1);
        }
        foreach(var x in top.Concat(children)){
            if(new[]{"uuid","xml ","free","skip","udta","Exif"}.Contains(x.type)){
                Array.Clear(b,x.start,x.end-x.start);Free(x.start,x.end-x.start);
            }
        }
        Check(meta.data==meta.start+8);
        p=meta.data+4;
        foreach(var x in children){
            byte[] replacement;
            if(edits.TryGetValue(x.start,out replacement)){
                Buffer.BlockCopy(replacement,0,b,p,replacement.Length);p+=replacement.Length;
            }else{
                Buffer.BlockCopy(b,x.start,b,p,x.end-x.start);p+=x.end-x.start;
            }
        }
        Put(b,meta.start,4,p-meta.start);
        if(p<meta.end){Array.Clear(b,p,meta.end-p);Free(p,meta.end-p);}
        return b;
    }
    void Free(int p,int n){
        Check(n>=8);Put(b,p,4,n);Put(b,p+4,4,0x66726565);
    }
    byte[] Rebuild(Box box,int first,List<Tuple<int,int>> parts,int width){
        Check(box.data==box.start+8);
        int header=first-box.start;
        byte[] r=new byte[header+parts.Sum(x=>x.Item2-x.Item1)];
        Buffer.BlockCopy(b,box.start,r,0,header);
        Put(r,0,4,r.Length);
        if(width>0)Put(r,header-width,width,parts.Count);
        foreach(var x in parts){
            Buffer.BlockCopy(b,x.Item1,r,header,x.Item2-x.Item1);header+=x.Item2-x.Item1;
        }
        return r;
    }
}
