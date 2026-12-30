using System;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class AccountWindow : Window
    {
        internal AccountWindow(PosDatabase db,long adminId)
        {
            Title="Create cashier"; Width=360; Height=270; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var p=new StackPanel { Margin=new Thickness(16) }; Content=p;
            p.Children.Add(new TextBlock { Text="Cashier username" }); var user=new TextBox(); p.Children.Add(user);
            p.Children.Add(new TextBlock { Text="Password (8+ characters)" }); var pass=new PasswordBox(); p.Children.Add(pass);
            p.Children.Add(new TextBlock { Text="Confirm password" }); var confirm=new PasswordBox(); p.Children.Add(confirm);
            var save=new Button { Content="Create cashier",Margin=new Thickness(0,10,0,0) }; p.Children.Add(save);
            save.Click+=(s,e)=> { try { if(pass.Password!=confirm.Password) throw new ArgumentException("Passwords do not match.");
                new AuthService(db).CreateCashier(adminId,user.Text,pass.Password); DialogResult=true;
            } catch(Exception ex) { MessageBox.Show(this,ex.Message); } };
        }
    }
}
