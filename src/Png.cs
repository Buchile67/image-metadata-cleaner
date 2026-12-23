using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;

partial class Parser {
 static readonly string[] Keep="IHDR PLTE IDAT IEND tRNS gAMA cHRM iCCP sRGB sBIT cICP mDCV cLLI acTL fcTL fdAT".Split();
 static readonly uint[] Table=Enumerable.Range(0,256).Select(x=>{
   uint c=(uint)x; for(int j=0;j<8;j++) c=(c>>1)^((c&1)>0?0xedb88320u:0); return c;
 }).ToArray();
 static byte[] Png(byte[] b){

  if(!b.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})) throw new Exception("PNG 文件头无效");
  int i=8,w=8; bool data=false,animated=false;
  while(true){
   if(b.Length-i<12) throw new Exception("文件不完整");
   long size=((long)b[i]<<24)+(b[i+1]<<16)+(b[i+2]<<8)+b[i+3];
   if(size>b.Length-i-12) throw new Exception("数据块长度错误");
   int end=i+(int)size+12;
   string t=Encoding.ASCII.GetString(b,i+4,4);
   if((i==8 && (t!="IHDR" || size!=13)) || (i!=8 && t=="IHDR")) throw new Exception("IHDR 错误");
   uint crc=0xffffffff;
   for(int p=i+4;p<end-4;p++) crc=Table[(crc^b[p])&255]^(crc>>8);
   if(~crc!=((uint)b[end-4]<<24 | (uint)b[end-3]<<16 | (uint)b[end-2]<<8 | b[end-1])) throw new Exception("CRC 校验失败 "+t);
   if(Keep.Contains(t)){
    if(i!=w) Buffer.BlockCopy(b,i,b,w,end-i);
    w+=end-i;
   }else if((b[i+4]&32)==0) throw new Exception("不支持的关键块 "+t);
   if(t=="acTL") animated=true;
   if(t=="IDAT") data=true;
   if(t=="IEND"){if(!data || size!=0) throw new Exception("图像数据异常");break;}
   i=end;
  }
  Array.Resize(ref b,w);
  return !animated && b[24]==8 && b[25]==6 && b[28]==0 ? StripAlphaPayload(b) : b;
 }
}
