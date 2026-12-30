using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class PaperFilm {
    const int W=1080,H=1920,N=420;
    static readonly Color Cream=Color.FromArgb(255,240,207), Mint=Color.FromArgb(121,237,214);
    static Bitmap sky,loopFrame;
    static readonly Bitmap[,,] glyphs=new Bitmap[2,5,7];
    static readonly string Marks=".:+x*#@";
    static bool paper;
    static double E(double x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
    static double Hash(int i){double x=Math.Sin(i*34.3527+2)*43758.54;return x-Math.Floor(x);}
    static PointF P(double x,double y){return new PointF((float)x,(float)y);}
    static Color C(int rgb){return Color.FromArgb(rgb|unchecked((int)0xff000000));}
    static void Text(Graphics g,string s,int n,Color c,float x,float y,bool mono=false){
        using(var b=new SolidBrush(c))
        using(var f=new Font(mono?"Consolas":"Bahnschrift",n,mono?FontStyle.Regular:FontStyle.Bold,GraphicsUnit.Pixel))
            g.DrawString(s,f,b,x,y,StringFormat.GenericTypographic);
    }
    static void Line(Graphics g,Color c,float w,PointF a,PointF b){
        using(var p=new Pen(c,w)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,a,b);}
    }
    static void Fill(Graphics g,Color c,float x,float y,float w,float h){
        using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
    }
    static void Face(Graphics g,Color a,Color b,params PointF[] p){
        float top=p[0].Y,bottom=top;
        foreach(var v in p){top=Math.Min(top,v.Y);bottom=Math.Max(bottom,v.Y);}
        if(bottom-top<1)return;
        using(var brush=new LinearGradientBrush(P(0,top),P(0,bottom),a,b))
            g.FillPolygon(brush,p);
    }
    static void GlyphFace(Graphics g,Color edge,Color baseColor,params PointF[] p){
        if(!paper){Face(g,edge,baseColor,p);return;}
        float left=p[0].X,right=left,top=p[0].Y,bottom=top;
        foreach(var v in p){
            left=Math.Min(left,v.X);right=Math.Max(right,v.X);
            top=Math.Min(top,v.Y);bottom=Math.Max(bottom,v.Y);
        }
        if(right-left<1||bottom-top<1)return;
        Face(g,Color.FromArgb(105,edge),Color.FromArgb(95,baseColor),p);
        GraphicsState clip=g.Save();
        using(var path=new GraphicsPath()){
            path.AddPolygon(p);
            g.SetClip(path,CombineMode.Intersect);
        }
        int hue=edge.R>210?0:1;
        for(int y=(int)top-5;y<=bottom+4;y+=8)for(int x=(int)left-4;x<=right+4;x+=7){
            int id=x+109*y;
            int shade=(int)(4*Hash(id+900));
            g.DrawImage(glyphs[hue,shade,(int)(Marks.Length*Hash(id))],x,y,10,12);
        }
        g.Restore(clip);
        for(int i=0;i<p.Length;i++)Line(g,Color.FromArgb(141,edge),.85f,p[i],p[(i+1)%p.Length]);
    }
    static void Background(){
        sky=new Bitmap(360,640);
        using(var g=Graphics.FromImage(sky))
        using(var b=new LinearGradientBrush(P(0,0),P(360,640),C(0x041019),C(0x0b262b)))g.FillRectangle(b,0,0,360,640);
        for(int h=0;h<2;h++)for(int shade=0;shade<5;shade++)for(int i=0;i<Marks.Length;i++){
            var bitmap=new Bitmap(10,12);
            using(var g=Graphics.FromImage(bitmap)){
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                Text(g,Marks[i].ToString(),10,Color.FromArgb(105+shade*35,h==0?Cream:Mint),0,0,true);
            }
            glyphs[h,shade,i]=bitmap;
        }
    }
    static double Terrain(double x){return 927+17*Math.Sin(x*.022)+9*Math.Sin(x*.071)+5*Math.Cos(x*.157);}
    static void Canyon(Graphics g,double t,double pan,double lip){
        for(int layer=0;layer<4;layer++){
            var pts=new PointF[29];
            pts[0]=P(-10,1530);
            for(int i=0;i<27;i++){
                double x=i*44-30;
                pts[i+1]=P(x,654+layer*128+92*Math.Sin(x*.0026+layer*1.7+pan*.002)+73*Hash(i*7+layer));
            }
            pts[28]=P(1130,1540);
            Face(g,Color.FromArgb(58,62+9*layer,130-11*layer,137-9*layer),Color.FromArgb(70,8,37,44),pts);
        }
        GraphicsState terrain=g.Save();
        g.SetClip(new RectangleF(0,0,(float)(lip+29),H));
        for(int x=-46;x<790;x+=28){
            double a=x-pan*.11,y=Terrain(x),next=Terrain(x+28),slope=Math.Abs(next-y)/28;
            Face(g,slope<.33?C(0x315f59):C(0x293f44),C(0x101f29),
                P(a,y),P(a+29,next),P(a+72,1455),P(a-10,1465));
        }
        g.Restore(terrain);
    }
    static void Water(Graphics g,double t,double lip){
        Face(g,C(0x092b33),C(0x10444a),P(-10,806),P(lip,806),P(lip+65,968),P(-10,968));
        Face(g,C(0x235c57),C(0x0a2129),P(lip,806),P(lip+65,968),P(lip+107,1505),P(lip+26,1505));
        for(int j=0;j<25;j++)for(int i=0;i<10;i++){
            int k=j*10+i;double z=j/24.0;
            double phase=(Hash(k)+t*(.25+.47*z))%1;
            double x=-55+phase*(lip+84), y=810+151*z+6*Math.Sin(x*.024-t*6+j);
            double len=12+(30+34*z)*Hash(k+510);
            for(int m=0;m<len/10;m++){
                double xx=x+m*9;if(xx>lip+52)break;
                g.DrawImageUnscaled(glyphs[1,j%3,(k+m)%Marks.Length],(int)xx,(int)y);
            }
        }
        for(int i=0;i<150;i++){
            double u=Hash(i+384), age=(Hash(i)+t*(.74+u*.7))%1;
            double x=lip+u*64+age*(13+Hash(i+89)*39);
            double y=813+155*u+age*age*634;
            g.DrawImageUnscaled(glyphs[1,(int)(4*(1-age)),i%Marks.Length],(int)x,(int)y);
        }
        for(int i=0;i<88;i++){
            double f=(Hash(i)+t*.43)%1,x=lip+58+260*f*(Hash(i+801)-.5);
            double y=1458-120*f*Hash(i+9);
            using(var b=new SolidBrush(Color.FromArgb((int)(24*(1-f)),Mint)))
                g.FillEllipse(b,(float)x,(float)y,(float)(9+110*f),(float)(9+45*f));
        }
    }
    static PointF Blend(PointF a,PointF b,double m){return P(a.X+(b.X-a.X)*m,a.Y+(b.Y-a.Y)*m);}
    static void Paper(Graphics g,double t,double x,double y,double m,double s,bool wipe){
        GraphicsState save=g.Save();
        g.TranslateTransform((float)x,(float)y);
        g.RotateTransform((float)(7*Math.Sin(t*3.6)*(1-m)-20*m+14*m*Math.Sin(t*2)));
        g.ScaleTransform((float)s,(float)s);
        var boat=new[]{P(-134,8),P(132,0),P(75,57),P(-80,62),P(-30,-81),P(31,-98),P(68,15),P(-69,19)};
        var glider=new[]{P(-117,-14),P(154,-13),P(29,23),P(-70,87),P(-109,-99),P(9,-22),P(12,-7),P(-54,5)};
        var p=new PointF[8];
        for(int i=0;i<p.Length;i++)p[i]=Blend(boat[i],glider[i],E(m+(i%3-1)*.09*Math.Sin(Math.PI*m)));
        Color highlight=Cream;
        paper=true;
        GlyphFace(g,C(0xa9e8d6),C(0x216253),p[0],p[1],p[2],p[3]);
        GlyphFace(g,highlight,C(0x957044),p[0],p[4],p[5],p[1],p[6],p[7]);
        GlyphFace(g,C(0xffedc6),C(0xb8854e),p[4],p[5],p[6],p[7]);
        GlyphFace(g,C(0xf6cf86),C(0x9c6342),p[7],p[6],p[1],p[2],p[3]);
        if(m>.02){
            PointF root=P(-35,2),nose=p[1];
            double lead=E((m-.02)/.58),trail=E((m-.27)/.73);
            PointF port=Blend(P(-49,-11),P(-127,-104),lead);
            PointF starboard=Blend(P(-66,33),P(-63,109),trail);
            GlyphFace(g,C(0xffefcb),C(0xb68a59),nose,port,root);
            GlyphFace(g,C(0xffdf9c),C(0xb37547),nose,root,starboard);
            GlyphFace(g,C(0xf5ca84),C(0x876044),root,nose,P(-53,19));
            Line(g,Color.FromArgb((int)(150*Math.Sin(Math.PI*m)),Mint),2,root,port);
            Line(g,Color.FromArgb((int)(175*Math.Sin(Math.PI*m)),Mint),2,root,starboard);
            Line(g,C(0x8d613e),1.8f,root,nose);
        }
        paper=false;
        Line(g,highlight,1.4f,p[4],p[5]);Line(g,highlight,1.4f,p[5],p[1]);
        g.Restore(save);
    }
    static void Frame(Graphics g,int frame){
        double t=frame/30.0,m=E((t-5.12)/1.8), flight=E((t-6.53)/4.18);
        double pan=E((t-3.9)/4.7)*179+flight*260, lip=690-pan;
        double x=272+E(t/6.7)*369+flight*565-pan;
        double y=858+11*Math.Sin(t*4.4)*(1-m)+m*23-flight*338;
        g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.DrawImage(sky,0,0,W,H);
        Water(g,t,lip);
        for(int i=0;i<160;i++){
            double xx=(Hash(i+7)*1110+t*(6+15*Hash(i)))%1110;
            double yy=306+Hash(i+614)*884+14*Math.Sin(t*1.7+i);
            if(Hash(i+814)>.74)g.DrawImageUnscaled(glyphs[1,0,i%4],(int)xx,(int)yy);
        }
        if(t<6.9)for(int i=0;i<60;i++){
            double age=(t*(.55+.78*E(t/5))+Hash(i))%1;
            double ox=x-22-age*(40+128*E(t/6)),oy=y+36+age*(11+52*Hash(i+82));
            Line(g,Color.FromArgb((int)(130*(1-age)),Mint),1.2f,P(ox,oy),P(ox+8+16*Hash(i+44),oy-1));
        }
        if(m>0&&t<9.5)for(int i=0;i<94;i++){
            double age=(t-6.2)-Hash(i)*1.14;if(age<0||age>1.36)continue;
            double dx=(Hash(i+201)-.49)*225*age,dy=Hash(i+302)*83*age+175*age*age;
            double ox=525-pan,oy=866;
            Line(g,Color.FromArgb((int)(210*(1-age/1.36)),Cream),2,P(ox+dx,oy+dy),P(ox+dx+7,oy+dy-5));
        }
        double wipe=E((t-11.15)/1.67);
        double hinge=E((t-4.1)/1.7)*(1-E((t-7.03)/1.4));
        if(t<13.0)Paper(g,t,x-450*wipe,y-52*wipe,m,1.16+.25*hinge+wipe*12,wipe>.05);
        Fill(g,Color.FromArgb(218,C(0x0a1a26)),60,1445,817,253);
        Text(g,"PAPER ESCAPE",74,Cream,67,119);
        Text(g,"GLYPHKIND / FOLD STUDY",22,Mint,75,212,true);
        Text(g,"RENDER.CS  /  LIVE GEOMETRY",21,Mint,84,1470,true);
        string[] code={"double lip = 690 - pan;","double x = 272 + E(t / 6.7) * 369;",
            "double m = E((t - 5.12) / 1.8);","double lead = E((m - .02) / .58);",
            "PointF port = Blend(hull, wing, lead);","double flight = E((t - 6.53) / 4.18);"};
        double tick=Math.Min(5.98,t*.56);
        int row=(int)tick;
        for(int j=Math.Max(0,row-2);j<=row;j++){
            string line=code[j];
            if(j==row)line=line.Substring(0,Math.Min(line.Length,(int)((tick-row)*line.Length*1.9)))+"▌";
            Text(g,line,33,j==row?Cream:C(0x9bb6b6),84,1516+47*(j-Math.Max(0,row-2)),true);
        }
        if(t>=12.58){
            double w=E((t-12.58)/.58);
            using(var attributes=new ImageAttributes()){
                var matrix=new ColorMatrix();matrix.Matrix33=(float)w;attributes.SetColorMatrix(matrix);
                g.DrawImage(loopFrame,new Rectangle(0,0,W,H),0,0,W,H,GraphicsUnit.Pixel,attributes);
            }
        }
    }
    public static void Export(string ffmpeg,string root){
        Background();
        string audio=Path.Combine(root,"foley.wav"),output=Path.Combine(root,"Paper-Boat-to-Glider.mp4");
        var config=new ProcessStartInfo(ffmpeg,
            "-y -v error -f rawvideo -pixel_format bgr24 -video_size 1080x1920 -framerate 30 -i - "+
            "-i \""+audio+"\" -c:v libx264 -threads 4 -preset veryfast -crf 17 -pix_fmt yuv420p -c:a aac "+
            "-af loudnorm=I=-17:TP=-1.5:LRA=9 -b:a 192k -ar 48000 -movflags +faststart -shortest \""+output+"\""){
            UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true};
        using(var ff=Process.Start(config))
        using(var bmp=new Bitmap(W,H,PixelFormat.Format24bppRgb)){
            byte[] bytes=new byte[W*H*3];
            for(int i=0;i<N;i++){
                using(var g=Graphics.FromImage(bmp))Frame(g,i);
                if(i==0)loopFrame=(Bitmap)bmp.Clone();
                if(i==220)bmp.Save(Path.Combine(root,"cover.png"));
                var lockBits=bmp.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                try{Marshal.Copy(lockBits.Scan0,bytes,0,bytes.Length);}finally{bmp.UnlockBits(lockBits);}
                ff.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
            }
            ff.StandardInput.Close();ff.WaitForExit();
            if(ff.ExitCode!=0)throw new Exception("Video encoding failed");
        }
    }
}

