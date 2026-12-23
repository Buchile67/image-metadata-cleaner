using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

partial class Parser {
    // NovelAI stores one bit per alpha sample, walking down each column.
    // Only re-encode when an exact signature and bounded length are present.
    static byte[] StripAlphaPayload(byte[] png) {
        var reader=new Parser(png);
        long count=(long)reader.Read(16,4)*reader.Read(20,4);
        if(count<152)return png;
        if(count>64000000)throw new InvalidDataException("RGBA 图片过大，无法检查隐藏数据");
        using(var input=new MemoryStream(png))
        using(var bitmap=new Bitmap(input,false))
        using(var encoded=new MemoryStream()){
            int width=bitmap.Width,height=bitmap.Height;
            var area=new Rectangle(0,0,width,height);
            var pixels=bitmap.LockBits(area,ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try {
                Check(pixels.Stride==width*4);
                var header=new byte[19];
                for(int i=0;i<152;i++){
                    int pos=(i%height)*pixels.Stride+(i/height)*4+3;
                    header[i/8]=(byte)((header[i/8]<<1)|(Marshal.ReadByte(pixels.Scan0,pos)&1));
                }
                string magic=Encoding.ASCII.GetString(header,0,15);
                if(magic!="stealth_pngcomp" && magic!="stealth_pnginfo")return png;
                int bits=new Parser(header).Read(15,4);
                Check(bits>0 && bits%8==0 && bits<=count-152);
                for(int i=0;i<152+bits;i++){
                    int pos=(i%height)*pixels.Stride+(i/height)*4+3;
                    byte a=Marshal.ReadByte(pixels.Scan0,pos);
                    Marshal.WriteByte(pixels.Scan0,pos,(byte)(a|1));
                }
            } finally {bitmap.UnlockBits(pixels);}
            bitmap.Save(encoded,ImageFormat.Png);
            var fresh=new Parser(encoded.ToArray());
            for(int k=16;k<29;k++)Check(fresh.b[k]==png[k]);
            // Keep the original display chunks. Use only the new IDAT stream.
            bool replaced=false;
            reader.Copy(0,8);
            for(int i=8;i<png.Length;){
                int end=checked(i+12+reader.Read(i,4));
                if(reader.S(i+4,4)!="IDAT")reader.Copy(i,end);
                else if(!replaced){
                    for(int j=8;j<fresh.b.Length;){
                        int next=checked(j+12+fresh.Read(j,4));
                        if(fresh.S(j+4,4)=="IDAT"){
                            reader.output.Write(fresh.b,j,next-j);
                            replaced=true;
                        }
                        j=next;
                    }
                }
                i=end;
            }
            Check(replaced);
            return reader.output.ToArray();
        }
    }
}
