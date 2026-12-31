using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace SupermarketPOS
{
    internal sealed class PaymentWindow : Window
    {
        private readonly TextBox cash=new TextBox(), mpesa=new TextBox(), reference=new TextBox();
        private readonly CheckBox verified=new CheckBox { Content="Merchant M-Pesa confirmation received (not customer SMS)" };
        private readonly TextBlock balance=new TextBlock { TextWrapping=TextWrapping.Wrap,FontSize=16,FontWeight=FontWeights.SemiBold };
        private readonly long total;
        internal long CashTender { get; private set; }
        internal long Mpesa { get; private set; }
        internal string Reference { get; private set; }
        internal PaymentWindow(long total)
        {
            this.total=total; Title="Devitas | Payment"; Width=510; Height=520; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var scroll=new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto }; Content=scroll;
            var p=new StackPanel { Margin=new Thickness(20) }; scroll.Content=p;
            p.Children.Add(new TextBlock { Text="Payment settlement",FontSize=24,FontWeight=FontWeights.Bold });
            p.Children.Add(new TextBlock { Text="Total due: KES "+(total/100m).ToString("N2"),FontSize=20,Margin=new Thickness(0,8,0,8) });
            p.Children.Add(new TextBlock { Text="M-Pesa amount (KES; 0 for cash only)" }); mpesa.Text="0"; p.Children.Add(mpesa);
            p.Children.Add(new TextBlock { Text="Cash received (KES)",Margin=new Thickness(0,8,0,0) }); p.Children.Add(cash);
            p.Children.Add(new TextBlock { Text="M-Pesa transaction reference",Margin=new Thickness(0,8,0,0) }); p.Children.Add(reference); p.Children.Add(verified);
            p.Children.Add(balance);
            var ok=new Button { Content="Confirm payment",Margin=new Thickness(0,12,0,0) }; p.Children.Add(ok); ok.Click+=(s,e)=>Submit();
            cash.TextChanged+=(s,e)=>UpdateBalance(); mpesa.TextChanged+=(s,e)=>UpdateBalance(); UpdateBalance();
        }
        private static long Parse(string value)
        {
            decimal v;
            if(!decimal.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||v<0||decimal.Round(v,2)!=v)
                throw new ArgumentException("Enter non-negative KES amounts with up to two decimal places.");
            return checked((long)(v*100));
        }
        private void UpdateBalance()
        {
            try {
                long m=Parse(mpesa.Text), c=string.IsNullOrWhiteSpace(cash.Text)?0:Parse(cash.Text);
                if(m>total) { balance.Text="M-Pesa exceeds total."; return; }
                long due=total-m;
                balance.Text="Cash due: KES "+(due/100m).ToString("N2")+" | "+(c>=due?"Change: KES "+((c-due)/100m).ToString("N2"):"Remaining: KES "+((due-c)/100m).ToString("N2"));
            } catch(Exception) { balance.Text="Enter valid payment amounts."; }
        }
        private void Submit()
        {
            try {
                Mpesa=Parse(mpesa.Text); CashTender=string.IsNullOrWhiteSpace(cash.Text)?0:Parse(cash.Text);
                if(Mpesa>total||CashTender<total-Mpesa) throw new ArgumentException("Payment does not cover the total.");
                if(Mpesa>0&&(verified.IsChecked!=true||string.IsNullOrWhiteSpace(reference.Text))) throw new ArgumentException("Verify merchant confirmation and enter the M-Pesa reference.");
                Reference=Mpesa>0?reference.Text.Trim():null; DialogResult=true;
            } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
    }
}
