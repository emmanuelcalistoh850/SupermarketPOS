using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class CheckoutSettingsWindow : Window
    {
        internal CheckoutSettingsWindow(PosDatabase db,long user)
        {
            var settings=new CheckoutSettings(db);
            Title="Checkout settings"; Width=400; Height=290; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var p=new StackPanel { Margin=new Thickness(16) }; Content=p;
            p.Children.Add(new TextBlock { Text="Discount rate (%) — optional at checkout" });
            var d=new TextBox { Text=(settings.Rate("discount_bps")/100m).ToString(CultureInfo.InvariantCulture) }; p.Children.Add(d);
            p.Children.Add(new TextBlock { Text="VAT rate (%) — already included in prices",Margin=new Thickness(0,12,0,0) });
            var t=new TextBox { Text=(settings.Rate("tax_bps")/100m).ToString(CultureInfo.InvariantCulture) }; p.Children.Add(t);
            p.Children.Add(new TextBlock { Text="Default 0%. Verify applicable tax rules before enabling.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8) });
            var save=new Button { Content="Save",Padding=new Thickness(8) }; p.Children.Add(save);
            save.Click+=(s,e)=> { try { settings.Save(user,Parse(d.Text),Parse(t.Text)); Close(); } catch(Exception ex) { MessageBox.Show(this,ex.Message); } };
        }
        private static int Parse(string s)
        {
            decimal v;
            if(!decimal.TryParse(s,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||v<0||v>100||decimal.Round(v,2)!=v) throw new ArgumentException("Enter 0–100 with at most two decimals.");
            return (int)(v*100);
        }
    }
}
