using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
namespace SupermarketPOS
{
    internal sealed class OpeningCashWindow : Window
    {
        internal long Amount { get; private set; }
        internal OpeningCashWindow()
        {
            Title="Open shift"; Width=360; Height=210; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var p=new StackPanel { Margin=new Thickness(16) }; Content=p;
            p.Children.Add(new TextBlock { Text="Opening cash float (KES)",FontSize=18 });
            var amount=new TextBox { Text="0.00",Margin=new Thickness(0,10,0,10) }; p.Children.Add(amount);
            var ok=new Button { Content="Open shift",Padding=new Thickness(8) }; p.Children.Add(ok);
            ok.Click+=(s,e)=> {
                decimal value;
                if(!decimal.TryParse(amount.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)||value<0||decimal.Round(value,2)!=value)
                { MessageBox.Show(this,"Enter a non-negative amount with at most two decimal places."); return; }
                try { Amount=checked((long)(value*100)); DialogResult=true; }
                catch(OverflowException) { MessageBox.Show(this,"Amount is too large."); }
            };
        }
    }
}
