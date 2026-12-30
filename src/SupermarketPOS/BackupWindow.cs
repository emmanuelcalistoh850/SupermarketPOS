using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class BackupWindow : Window
    {
        internal BackupWindow(PosDatabase db)
        {
            Title="Database backup"; Width=470; Height=220; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var panel=new StackPanel { Margin=new Thickness(16) }; Content=panel;
            panel.Children.Add(new TextBlock { Text="Local database backup",FontSize=22,FontWeight=FontWeights.Bold });
            panel.Children.Add(new TextBlock { Text="Create a consistent SQLite snapshot. Save to a separate drive and keep a second copy. Restore requires the POS to be stopped.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8) });
            var button=new Button { Content="Create backup",Padding=new Thickness(8) }; panel.Children.Add(button);
            button.Click+=(s,e)=> {
                var file=new SaveFileDialog { Filter="SQLite database (*.db)|*.db",FileName="POS-backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".db",OverwritePrompt=false };
                if(file.ShowDialog(this)!=true) return;
                try { db.Backup(file.FileName); MessageBox.Show(this,"Backup created: "+file.FileName); }
                catch(Exception ex) { MessageBox.Show(this,"Backup failed: "+ex.Message); }
            };
        }
    }
}
