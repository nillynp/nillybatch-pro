using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using Glyph=NillyHub.AkIcon;
using Draw=NillyHub.AkDraw;
namespace NillyBatchPro
{
    internal sealed partial class MainForm
    {
        private Button _account;
        private Label _logo;
        private Panel _emptyImg,_emptyRen;
        private void BuildSuiteBar() {
            _logo=new Label {Text="NillyBatch Pro",Font=new Font("Segoe UI",11.5f,FontStyle.Bold),Bounds=new Rectangle(50,0,144,60),TextAlign=ContentAlignment.MiddleLeft};
            _topBar.Controls.Add(_logo);
            var logo=NillyHub.IconLoader.LoadEmbeddedResourceIcon("NillyBatchPro.ico",22);
            if(logo==null && Icon!=null)logo=Icon.ToBitmap();
            _topBar.Paint+=delegate(object sender,PaintEventArgs e) {
                if(logo!=null)e.Graphics.DrawImage(logo,20,19,22,22);
                
            };
            _topBar.Disposed+=delegate {if(logo!=null)logo.Dispose();};
            _account=new Button {Text="",FlatStyle=FlatStyle.Flat,Width=57,Height=42,Cursor=Cursors.Hand,AccessibleName="Λογαριασμός"};
            _account.FlatAppearance.BorderSize=0;
            _account.Paint+=delegate(object sender,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                var c=_owner==""?_theme.TextPrimary:_theme.AccentBg;
                using(var brush=new SolidBrush(_theme.BtnBg))g.FillEllipse(brush,4,5,32,32);
                using(var p=new Pen(_owner==""?_theme.TextMuted:c,1f))g.DrawEllipse(p,4,5,32,32);
                Draw.DrawIcon(g,Glyph.Person,20,21,19,c);
                using(var p=new Pen(c,1.5f))g.DrawLines(p,new Point[]{new Point(43,19),new Point(47,23),new Point(51,19)});
            };
            _account.Click+=delegate{ShowAccountMenu();};
            _topBar.Controls.Add(_account);
            _btnTabImg.Bounds=new Rectangle(206,9,92,44);
            _btnTabRen.Bounds=new Rectangle(302,9,127,44);
            _btnTheme.Size=new Size(36,34);
            _btnAddFiles.Height=_btnClear.Height=_btnAddFolder.Height=34;
            _btnTabImg.Hint="Εικόνες (Ctrl+1)"; _btnTabRen.Hint="Μετονομασία (Ctrl+2)";
            _btnTheme.Hint="Αλλαγή θέματος";
            _emptyImg=EmptyPanel(_panelImg,false);
            _emptyRen=EmptyPanel(_panelRen,true);
            _lvImg.Resize+=delegate{FitColumns(_lvImg,false);};
            _lvRen.Resize+=delegate{FitColumns(_lvRen,true);};
            _lvImg.Font=_lvRen.Font=new Font("Segoe UI",10f);
            var sizes=new ImageList{ImageSize=new Size(1,38)};
            _lvImg.SmallImageList=_lvRen.SmallImageList=sizes;
            Disposed+=delegate{sizes.Dispose();};
            _lblFooter.Tag="MUTED";
        }
        private void ShowAccountMenu() {
            var menu=NillyHub.HubMenuColors.CreateMenu(_theme.IsDark,new Font("Segoe UI",10f));
            var header=menu.Items.Add(Member?"Nilly Graphics   ·   Συνδεδεμένος":"Nilly Graphics   ·   Επισκέπτης");
            header.ForeColor=_theme.AccentBg;
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Member?"Ο λογαριασμός μου":"Σύνδεση / Εγγραφή",null,delegate {BeginInvoke((Action)ManageAccount);});
            menu.Items.Add(_theme.IsDark?"Φωτεινό θέμα":"Σκούρο θέμα",null,delegate{ChangeTheme();});
            foreach(ToolStripItem item in menu.Items)if(!(item is ToolStripSeparator))item.Padding=new Padding(10,9,10,9);
            menu.Closed+=delegate {BeginInvoke((Action)delegate{menu.Dispose();});};
            menu.Show(_account,new Point(_account.Width-menu.PreferredSize.Width,_account.Height+4));
        }
        private void StyleSuite(){
            _topBar.BackColor=_theme.CardBg;
            _logo.ForeColor=_theme.TextPrimary;
            _topBar.Invalidate(true);
            _account.BackColor=_topBar.BackColor;
            _lblFooter.Text=(!Member?"Επισκέπτης  ·  Χωρίς αποθήκευση  ":_unreadable?"Αδυναμία ανάγνωσης ρυθμίσεων  ":"Συνδεδεμένος  ·  Τοπικές ρυθμίσεις  ")+"   |     Ctrl+1  Εικόνες      Ctrl+2  Μετονομασία";
            foreach(Panel p in new[]{_emptyImg,_emptyRen}){p.BackColor=_theme.CardBg;p.Invalidate(true);}
        }
        private ComboBox SuiteChoice(){
            var box=new SuiteCombo{FlatStyle=FlatStyle.Flat,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=19};
            box.DrawItem+=delegate(object sender,DrawItemEventArgs e){
                if(e.Index<0)return;
                bool selected=box.DroppedDown && (e.State & DrawItemState.Selected)!=0;
                using(var brush=new SolidBrush(selected?_theme.AccentBg:_theme.InputBg))e.Graphics.FillRectangle(brush,e.Bounds);
                TextRenderer.DrawText(e.Graphics,box.Items[e.Index].ToString(),box.Font,e.Bounds,selected?_theme.AccentText:_theme.TextPrimary,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                
            };
            return box;
        }
        private sealed class SuiteCombo:ComboBox {
            protected override void WndProc(ref Message m){
                base.WndProc(ref m);
                if(!IsHandleCreated || IsDisposed || (m.Msg!=15 && m.Msg!=791 && m.Msg!=792))return;
                using(var g=m.Msg==15||m.WParam==IntPtr.Zero?CreateGraphics():Graphics.FromHdc(m.WParam)){
                    bool dark=BackColor.GetBrightness()<0.5f;
                    using(var fill=new SolidBrush(BackColor)){
                        g.FillRectangle(fill,Width-19,0,19,Height);
                        g.FillRectangle(fill,0,0,Width,2);g.FillRectangle(fill,0,Height-2,Width,2);
                        g.FillRectangle(fill,0,0,2,Height);
                    }
                    using(var edge=new Pen(Focused?Color.FromArgb(252,150,31):dark?Color.FromArgb(74,79,91):Color.FromArgb(184,192,206),2))
                        g.DrawRectangle(edge,0,0,Width,Height);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    int x=Width-11,y=Height/2;
                    using(var p=new Pen(ForeColor,1.3f))g.DrawLines(p,new[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
                }
            }
        }
        private sealed class SuiteSlider:TrackBar{
            internal SuiteSlider(){
                SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
                ValueChanged+=delegate{Invalidate();};
                GotFocus+=delegate{Invalidate();};LostFocus+=delegate{Invalidate();};
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
                int y=Height/2,x=11+(Width-22)*(Value-Minimum)/Math.Max(1,Maximum-Minimum);
                var accent=BackColor.GetBrightness()<0.5f?Color.FromArgb(252,150,31):Color.FromArgb(224,118,12);
                using(var selected=new Pen(accent,4))
                using(var track=new Pen(Color.FromArgb(95,130,138,150),4))
                using(var thumb=new SolidBrush(accent)){
                    g.DrawLine(track,11,y,Width-11,y);g.DrawLine(selected,11,y,x,y);
                    g.FillEllipse(thumb,x-6,y-6,12,12);
                    if(Focused)g.DrawEllipse(track,x-8,y-8,16,16);
                }
            }
        }
        private sealed class SuiteProgress:ProgressBar{
            internal SuiteProgress(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);}
            protected override void OnPaint(PaintEventArgs e){
                e.Graphics.Clear(BackColor);
                using(var b=new SolidBrush(ForeColor))e.Graphics.FillRectangle(b,0,0,(int)((long)Width*Value/Math.Max(1,Maximum)),Height);
            }
        }
        private void FitColumns(ListView lv,bool rename){
            int w=Math.Max(508,lv.ClientSize.Width);
            int[] sizes=rename?new[]{(w-115)/2,w-115-(w-115)/2,115}:new[]{w-368,93,164,111};
            for(int i=0;i<sizes.Length;i++) if(lv.Columns[i].Width!=sizes[i])lv.Columns[i].Width=sizes[i];
        }
        private void UpdateEmpty(){
            if(_emptyImg==null||_emptyRen==null)return;
            _emptyImg.Visible=_imgFiles.Count==0;_lvImg.Visible=_imgFiles.Count!=0;
            _emptyRen.Visible=_renFiles.Count==0;_lvRen.Visible=_renFiles.Count!=0;
            _btnClear.Enabled=_activeTab==0?_imgFiles.Count>0:_renFiles.Count>0;
        }
        private Panel EmptyPanel(Panel host,bool rename){
            var p=new Panel{Dock=DockStyle.Fill,AllowDrop=true};
            host.Controls.Add(p); p.BringToFront();
            p.DragEnter+=delegate(object s,DragEventArgs e){if(!_internalDrag && e.Data!=null && e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
            p.DragDrop+=OnDragDropFiles;
            var files=MakeBtn("Επιλογή αρχείων",166,42,AkKind.Primary,AkIcon.Plus,PromptAddFiles);
            var folder=MakeBtn("Άνοιγμα φακέλου",171,42,AkKind.Secondary,AkIcon.Folder,PromptAddFolder);
            p.Controls.AddRange(new Control[]{files,folder});
            p.Resize+=delegate {
                files.Location=new Point(p.Width/2-175,p.Height/2+68);
                folder.Location=new Point(p.Width/2+3,p.Height/2+68);
                p.Invalidate();
            };
            p.Paint+=delegate(object s,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                int x=p.Width/2,y=p.Height/2;
                using(var border=new Pen(_theme.CardBorder,1){DashPattern=new float[]{6,5}})
                    g.DrawRectangle(border,12,12,p.Width-25,p.Height-25);
                using(var title=new Font("Segoe UI",17f,FontStyle.Bold))
                using(var desc=new Font("Segoe UI",10f)){
                    TextRenderer.DrawText(g,rename?"Σύρε αρχεία εδώ":"Σύρε εικόνες εδώ",title,new Rectangle(0,y-18,p.Width,38),_theme.TextPrimary,TextFormatFlags.HorizontalCenter);
                    TextRenderer.DrawText(g,rename?"Δες τα νέα ονόματα πριν εφαρμόσεις τις αλλαγές.":"Άλλαξε διαστάσεις, μορφή και ποιότητα σε μία κίνηση.",desc,new Rectangle(0,y+23,p.Width,30),_theme.TextMuted,TextFormatFlags.HorizontalCenter);
                }
                g.TranslateTransform(x,y-78);
                using(var outline=new Pen(_theme.AccentBg,2.4f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
                using(var behind=new Pen(_theme.TextMuted,2))
                using(var fill=new SolidBrush(_theme.CardBg))
                using(var tint=new SolidBrush(Color.FromArgb(22,_theme.AccentBg)))
                using(var sun=new SolidBrush(_theme.AccentBg))
                using(var shape=new GraphicsPath()){
                    shape.AddArc(-42,-31,18,18,180,90);shape.AddArc(24,-31,18,18,270,90);
                    shape.AddArc(24,13,18,18,0,90);shape.AddArc(-42,13,18,18,90,90);shape.CloseFigure();
                    var state=g.Save();
                    g.TranslateTransform(-9,-7);g.RotateTransform(-12);g.DrawPath(behind,shape);g.Restore(state);
                    g.FillPath(fill,shape);g.FillPath(tint,shape);g.DrawPath(outline,shape);
                    if(rename){
                        g.DrawLine(outline,-25,-14,-25,14);g.DrawLine(outline,-29,-14,-21,-14);g.DrawLine(outline,-29,14,-21,14);
                        g.DrawLine(behind,-12,0,26,0);g.DrawLine(behind,-12,10,12,10);g.DrawLine(behind,-12,-10,17,-10);
                    }else{
                        g.FillEllipse(sun,12,-20,11,11);
                        g.DrawLines(outline,new Point[]{new Point(-32,18),new Point(-12,-7),new Point(7,14),new Point(19,3),new Point(32,18)});
                    }
                }
            };
            return p;
        }
    }
}
