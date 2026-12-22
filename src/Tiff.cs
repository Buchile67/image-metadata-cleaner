using System;
using System.Linq;
using System.Collections.Generic;

partial class Parser {
    // Preserve the original offsets. Copy only rendering fields and compressed
    // strips/tiles into a zero-filled file, leaving no orphan EXIF or GPS IFD.
    byte[] Tiff(){
        bool le=b[0]==73;
        var r=new byte[b.Length];
        Buffer.BlockCopy(b,0,r,0,8);
        int page=Read(4,4,le);
        var visited=new HashSet<int>();
        var tags=new HashSet<int>{254,255,256,257,258,259,262,263,264,265,266,273,274,
            277,278,279,280,281,282,283,284,286,287,288,289,290,291,292,293,296,297,
            301,317,318,319,320,321,322,323,324,325,332,334,336,338,339,340,341,342,
            347,529,530,531,532,34675};
        int[] widths={0,1,1,2,4,8,1,1,2,4,8,4,8};
        long budget=b.Length*3L;
        Check(page>=8);
        while(page!=0){
            Check(page>=8 && visited.Add(page) && visited.Count<=65535);
            int n=Read(page,2,le),q=page+2;
            Check(n<=(b.Length-q-4)/12);
            int[] starts=null,sizes=null;
            for(int i=0;i<n;i++){
                int p=page+2+12*i,tag=Read(p,2,le);
                if(tag==330 || tag==50706 || tag==513)
                    throw new System.IO.InvalidDataException("不支持子图、RAW 或旧式 JPEG TIFF");
                if(!tags.Contains(tag))continue;
                int type=Read(p+2,2,le),count=Read(p+4,4,le);
                Check(type>0 && type<widths.Length);
                int w=widths[type],len=checked(count*w);
                int value=len>4?Read(p+8,4,le):p+8;
                Check(value>=8 && value<=b.Length-len && (budget-=len)>=0);
                Buffer.BlockCopy(b,p,r,q,len>4?12:8+len);
                if(len>4)Buffer.BlockCopy(b,value,r,value,len);
                if(tag==273||tag==324||tag==279||tag==325){
                    Check((type==3||type==4)&&count>0 && count<=4000000);
                    int[] list=new int[count];
                    for(int j=0;j<count;j++)list[j]=Read(value+j*w,w,le);
                    if(tag==273||tag==324)starts=list;else sizes=list;
                }
                q+=12;
            }
            Check(starts!=null && sizes!=null && starts.Length==sizes.Length);
            for(int j=0;j<starts.Length;j++){
                Check(starts[j]>=8 && sizes[j]>0 && (budget-=sizes[j])>=0);
                Buffer.BlockCopy(b,starts[j],r,starts[j],sizes[j]);
            }
            Put(r,page,2,(q-page-2)/12,le);
            page=Read(page+2+n*12,4,le);
            Put(r,q,4,page,le);
        }
        return r;
    }
}
