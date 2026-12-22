using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

partial class Parser {
    readonly byte[] b;
    readonly MemoryStream output = new MemoryStream();
    public Parser(byte[] bytes) { b=bytes; }
    static void Check(bool ok) {
        if (!ok) throw new InvalidDataException("文件损坏或布局暂不支持");
    }
    string S(int p,int n) { return Encoding.ASCII.GetString(b,p,n); }
    int Read(int p,int n,bool le=false) {
        Check(n>=0 && n<=8 && p>=0 && p<=b.Length-n);
        int v=0;
        for(int j=0;j<n;j++) v=checked(v*256+b[p+(le?n-j-1:j)]);
        return v;
    }
    static void Put(byte[] dest,int p,int n,int v,bool le=false) {
        for(int j=0;j<n;j++){dest[p+(le?j:n-j-1)]=(byte)v;v>>=8;}
        Check(v==0);
    }
    void Copy(int p,int end) { output.Write(b,p,end-p); }
    public static string Detect(byte[] h) {
        if(h.Length<12)return null;
        string s=Encoding.ASCII.GetString(h,0,12);
        if(h[0]==137 && s.Substring(1,7)=="PNG\r\n\x1a\n")return "PNG";
        if(h[0]==255 && h[1]==216 && h[2]==255)return "JPEG";
        if(s.StartsWith("GIF87a")||s.StartsWith("GIF89a"))return "GIF";
        if(s.StartsWith("RIFF") && s.Substring(8)=="WEBP")return "WebP";
        if(s.StartsWith("BM"))return "BMP";
        if(s.Substring(0,4)=="II*\0"||s.Substring(0,4)=="MM\0*")return "TIFF";
        if(s.Substring(4,4)=="ftyp"){
            string brand=s.Substring(8);
            if(brand=="avif"||brand=="avis")return "AVIF";
            if("heic heix hevc hevx mif1 msf1".Split().Contains(brand))return "HEIF";
        }
        if(s.Substring(4,4)=="jP  " && h[0]==0)return "JP2";
        if(s.Substring(4,4)=="JXL " && h[0]==0)return "JXL";
        if(s.Substring(0,4)=="\0\0\u0001\0")return "ICO";
        return null;
    }
    public byte[] Strip(string kind) {
        switch(kind) {
            case "PNG": return Png(b);
            case "JPEG": Jpeg(); break;
            case "GIF": Gif(); break;
            case "WebP": return Webp();
            case "BMP": return Bmp();
            case "TIFF": return Tiff();
            case "HEIF": case "AVIF": return Heif();
            case "JP2": case "JXL": return Boxes(kind);
            case "ICO": return Icon();
            default: throw new InvalidDataException();
        }
        return output.ToArray();
    }
    // Scan entropy-coded data through stuffed bytes and restart markers.
    void Jpeg() {
        Copy(0,2);
        int p=2; bool scan=false;
        while(p<b.Length){
            int start=p;
            Check(b[p]==255);
            while(b[p]==255)p++;
            int tag=b[p++];
            if(tag==217){Check(scan); Copy(start,p);return;}
            Check(tag!=0 && tag!=216);
            int n=Read(p,2);
            Check(n>=2 && n<=b.Length-p);
            int end=p+n;
            bool app=tag>=224 && tag<=239;
            if(tag==226 && n>=6 && S(p+2,4)=="MPF\0") throw new InvalidDataException("跳过多图 JPEG / 增益图");
            if(tag==225 && n>=16 && S(p+2,6)=="Exif\0\0")Orientation(p+8,end);
            if(tag==224 && n>=16 && S(p+2,5)=="JFIF\0"){
                output.Write(new byte[]{255,224,0,16},0,4);
                Copy(p+2,p+14);output.WriteByte(0);output.WriteByte(0);
            } else if((!app && tag!=254) || (tag==226 && n>=14 && S(p+2,12)=="ICC_PROFILE\0") ||
                     (tag==238 && n>=7 && S(p+2,5)=="Adobe"))Copy(start,end);
            p=end;
            if(tag==218){
                scan=true;
                int a=p;
                while(true){
                    p=Array.IndexOf(b,(byte)255,p);
                    Check(p>=0 && p<b.Length-1);
                    if(b[p+1]!=0 && (b[p+1]<208||b[p+1]>215))break;
                    p+=2;
                }
                Copy(a,p);
            }
        }
        Check(false);
    }
    // Recreate only the orientation tag so phone photographs stay upright.
    void Orientation(int a,int end){
        bool le=S(a,2)=="II";
        if(!le && S(a,2)!="MM")return;
        if(Read(a+2,2,le)!=42)return;
        int p=checked(a+Read(a+4,4,le));
        Check(p<=end-2);
        int count=Read(p,2,le);p+=2;
        Check(count<=(end-p)/12);
        for(int j=0;j<count;j++,p+=12){
            if(Read(p,2,le)!=274 || Read(p+2,2,le)!=3)continue;
            int o=Read(p+8,2,le);
            if(o>=2 && o<=8){
                byte[] segment={255,225,0,34,69,120,105,102,0,0,73,73,42,0,8,0,0,0,1,0,18,1,3,0,1,0,0,0,(byte)o,0,0,0,0,0,0,0};
                output.Write(segment,0,segment.Length);
            }
            return;
        }
    }
    void Gif(){
        int p=13+Palette(b[10]);Copy(0,p);bool frame=false;
        while(p<b.Length){
            int a=p,tag=b[p++];bool keep=true;
            if(tag==59){Check(frame);Copy(a,p);return;}
            if(tag==44){frame=true;p+=10+Palette(b[p+8]);}
            else {
                Check(tag==33);
                int label=b[p++];
                keep=label==249 || label==1 || (label==255 && b[p]==11 &&
                    new[]{"NETSCAPE2.0","ANIMEXTS1.0"}.Contains(S(p+1,11)));
            }
            while(b[p]!=0)p+=1+b[p];
            p++;
            if(keep)Copy(a,p);
        }
        Check(false);
    }
    static int Palette(int flags){return (flags&128)==0?0:6<<(flags&7);}
    byte[] Webp(){
        int end=checked(8+Read(4,4,true));
        Check(end<=b.Length);Copy(0,12);bool image=false;
        for(int p=12;p<end;){
            string t=S(p,4);
            int n=Read(p+4,4,true),next=checked(p+8+n+(n&1));
            Check(next<=end);
            if(t=="VP8X"){Check(n==10);b[p+8]&=0xf3;}
            if(t=="VP8 "||t=="VP8L"||t=="ANMF")image=true;
            if(t!="EXIF" && t!="XMP ")Copy(p,next);
            p=next;
        }
        Check(image);
        byte[] r=output.ToArray();Put(r,4,4,r.Length-8,true);return r;
    }
    byte[] Bmp(){
        int header=Read(14,4,true),end=Read(2,4,true),pixels=Read(10,4,true);
        Check(new[]{12,40,52,56,108,124}.Contains(header) && end<=b.Length && pixels>=14+header && end>pixels);
        Array.Clear(b,6,4);
        if(header==124 && S(70,4)=="KNIL") throw new InvalidDataException("跳过外链色彩配置");
        return b.Take(end).ToArray();
    }
    byte[] Icon(){
        int count=Read(4,2,true),head=6+16*count;
        Check(count>0 && head<b.Length);
        byte[] table=b.Take(head).ToArray();Copy(0,head);
        for(int i=6;i<head;i+=16){
            int n=Read(i+8,4,true),p=Read(i+12,4,true);
            Check(p>=head && n>=12 && p<=b.Length-n && output.Length+n<=b.Length);
            byte[] item=new byte[n];Buffer.BlockCopy(b,p,item,0,n);
            if(Detect(item)=="PNG")item=Png(item);
            else Check(Read(p,4,true)==40);
            Put(table,i+8,4,item.Length,true);Put(table,i+12,4,(int)output.Length,true);
            output.Write(item,0,item.Length);
        }
        output.Position=0;output.Write(table,0,head);return output.ToArray();
    }
}
