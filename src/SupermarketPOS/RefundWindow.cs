using System;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class RefundWindow : Window
    {
        internal RefundWindow(PosDatabase db,long user)
        {
            Title="Full receipt refund"; Width=480; Height=400; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var p=new StackPanel { Margin=new Thickness(16) }; Content=p;
            p.Children.Add(new TextBlock { Text="Administrator only. Full sale only; all items must be returned to sellable stock.",TextWrapping=TextWrapping.Wrap });
            p.Children.Add(new TextBlock { Text="Original receipt number" }); var receipt=new TextBox(); p.Children.Add(receipt);
            p.Children.Add(new TextBlock { Text="Reason" }); var reason=new TextBox(); p.Children.Add(reason);
            p.Children.Add(new TextBlock { Text="M-Pesa refund reference (if applicable)" }); var reference=new TextBox(); p.Children.Add(reference);
            var confirm=new CheckBox { Content="M-Pesa refund confirmed by merchant" }; p.Children.Add(confirm);
            var go=new Button { Content="Record full refund",Padding=new Thickness(8),Margin=new Thickness(0,12,0,0) }; p.Children.Add(go);
            go.Click+=(s,e)=> {
                if(MessageBox.Show(this,"Record refund and restore all items to stock?","Confirm",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
                try { new RefundService(db).Refund(user,receipt.Text,reason.Text,confirm.IsChecked==true,reference.Text); MessageBox.Show(this,"Refund recorded."); Close(); }
                catch(Exception ex) { MessageBox.Show(this,ex.Message); }
            };
        }
    }
}
