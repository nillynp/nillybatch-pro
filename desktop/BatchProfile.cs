using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using NillyShellAI;
using NillyHub;

namespace NillyBatchPro
{
    internal sealed partial class MainForm
    {
        private readonly FileStream _lease;
        private readonly string _owner="";
        private bool _unreadable;
        internal bool ReloadProfile { get; private set; }

        private bool Member {
            get {
                if(_owner=="" || _lease==null || !AccountScope.CanPersist || _owner!=AccountScope.Key) return false;
                string current;
                return HubIdentity.Load(out current)!="" && current==_owner;
            }
        }
        private string ThemePath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyHub","profiles",_owner,"suite.theme"); }
        }
        private void ChangeTheme() {
            ChooseTheme(_theme.IsDark?BatchTheme.Win11Light():BatchTheme.Win11Dark());
        }
        private void ChooseTheme(BatchTheme value) {
            ApplyTheme(value);
            if(!Member) return;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
                WriteAtomic(ThemePath,Encoding.ASCII.GetBytes(_theme.IsDark ? "dark" : "light"));
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        private static void WriteAtomic(string file, byte[] data) {
            string tmp=Path.Combine(Path.GetDirectoryName(file),Guid.NewGuid().ToString("N")+".tmp");
            try {
                File.WriteAllBytes(tmp,data);
                if(File.Exists(file)) File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } finally { if(File.Exists(tmp))File.Delete(tmp); }
        }
        private byte[] Entropy(string path) {
            return Encoding.UTF8.GetBytes("NillyBatchPro|"+_owner+"|"+Path.GetFileName(path));
        }
        private void WritePrivate(string path,byte[] plain) {
            try {
                if(!Member)throw new UnauthorizedAccessException();
                WriteAtomic(path, ProtectedData.Protect(plain,Entropy(path),DataProtectionScope.CurrentUser));
            } finally { Array.Clear(plain,0,plain.Length); }
        }
        private byte[] ReadPrivate(string path) {
            if(!Member)throw new UnauthorizedAccessException();
            return ProtectedData.Unprotect(File.ReadAllBytes(path),Entropy(path),DataProtectionScope.CurrentUser);
        }
        private string ReadPrivateText(string path) {
            byte[] data=ReadPrivate(path);
            try {return Encoding.UTF8.GetString(data);}finally{Array.Clear(data,0,data.Length);}
        }
        private string SettingsPath {
            get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyBatchPro","profiles",_owner,"settings.bin");}
        }
        // Keep only numeric preferences. File names, free text, undo data and overwrite are session-only.
        private bool SaveSettings() {
            if(!Member || _unreadable) return false;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                WritePrivate(SettingsPath,new byte[]{1,(byte)_cmbFmt.SelectedIndex,(byte)_cmbResize.SelectedIndex,
                    (byte)_trkQuality.Value,(byte)_cmbWmPos.SelectedIndex,(byte)_trkWmOpacity.Value,
                    (byte)((_chkSeoName.Checked?1:0)|(_chkExifRot.Checked?2:0)|(_chkGreeklish.Checked?4:0)|(_chkLowerExt.Checked?8:0)),
                    (byte)_cmbCaseMode.SelectedIndex,(byte)_cmbNumPos.SelectedIndex});
                return true;
            } catch(IOException){} catch(UnauthorizedAccessException){} catch(CryptographicException){}
            return false;
        }
        private void LoadSettings() {
            if(!Member)return;
            try {
                if(File.Exists(ThemePath) && File.ReadAllText(ThemePath).Trim()=="light") _theme=BatchTheme.Win11Light();
                if(!File.Exists(SettingsPath))return;
                var v=ReadPrivate(SettingsPath);
                if(v.Length!=9||v[0]!=1||v[1]>=_cmbFmt.Items.Count||v[2]>=_cmbResize.Items.Count||
                    v[3]<30||v[3]>100||v[4]>=_cmbWmPos.Items.Count||v[5]<10||v[5]>90||
                    v[6]>15||v[7]>=_cmbCaseMode.Items.Count||v[8]>=_cmbNumPos.Items.Count) {
                    _unreadable=true;return;
                }
                _cmbFmt.SelectedIndex=v[1]; _cmbResize.SelectedIndex=v[2]; _trkQuality.Value=v[3];
                _cmbWmPos.SelectedIndex=v[4]; _trkWmOpacity.Value=v[5];
                _lblQualityVal.Text="Ποιότητα JPG: "+v[3]+"%"; _lblWmOpVal.Text="Αδιαφάνεια: "+v[5]+"%";
                _chkSeoName.Checked=(v[6]&1)!=0; _chkExifRot.Checked=(v[6]&2)!=0;
                _chkGreeklish.Checked=(v[6]&4)!=0; _chkLowerExt.Checked=(v[6]&8)!=0;
                _cmbCaseMode.SelectedIndex=v[7]; _cmbNumPos.SelectedIndex=v[8];
            } catch(IOException){_unreadable=true;}catch(UnauthorizedAccessException){_unreadable=true;}catch(CryptographicException){_unreadable=true;}
        }
        private void ManageAccount() {
            if(_batchRunning) {MessageBox.Show(this,"Περίμενε να ολοκληρωθεί η μετατροπή ή πάτησε Διακοπή.","NillyBatch Pro");return;}
            if(Member && !SaveSettings()) {
                MessageBox.Show(this,"Δεν αποθηκεύτηκαν οι ρυθμίσεις.","NillyBatch Pro");
            }
            if(_lease==null) {
                MessageBox.Show(this,"Ο λογαριασμός δεν είναι διαθέσιμος. Άνοιξε ξανά την εφαρμογή αφού κλείσεις το παράθυρο σύνδεσης της σουίτας.","NillyBatch Pro");
                return;
            }
            bool available=false;
            
            try {
                available=AccountScope.Change(_lease,delegate {
                    using(var dialog=new AccountDialog(_theme.IsDark,1f,HubIdentity.Load(),delegate(string value,string scope){
                        if(value=="")HubIdentity.Forget();else HubIdentity.Remember(value,scope);
                    },HubIdentity.Post)) dialog.ShowDialog(this);
                    return true;
                });
            } catch(IOException){} catch(UnauthorizedAccessException){}
            string next;
            HubIdentity.Load(out next);
            if(next!=_owner || (next!="" && !Member) ) {
                ReloadProfile=true;

                Close();
                return;
            }
            
            if(!available) MessageBox.Show(this,"Κλείσε τις άλλες εφαρμογές της σουίτας που χρησιμοποιούν τον λογαριασμό και δοκίμασε ξανά.","NillyBatch Pro");
        }
    }
}