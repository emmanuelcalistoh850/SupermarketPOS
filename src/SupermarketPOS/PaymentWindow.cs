using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    internal sealed class PaymentWindow : Window
    {
        private readonly ComboBox method=new ComboBox();
        private readonly TextBox amount=new TextBox(), reference=new TextBox();
        private readonly CheckBox verified=new CheckBox { Content="Merchant confirmation received (not customer SMS)" };
        private readonly TextBlock instructions=new TextBlock { TextWrapping=TextWrapping.Wrap };
        private readonly long total;
        internal string Method { get; private set; }
        internal long Tender { get; private set; }
        internal string Reference { get; private set; }
        internal PaymentWindow(long total)
        {
            this.total=total; Title="Payment"; Width=430; Height=390; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var p=new StackPanel { Margin=new Thickness(18) }; Content=p;
            p.Children.Add(new TextBlock { Text="Total: KES "+(total/100m).ToString("N2"), FontSize=24,FontWeight=FontWeights.Bold });
            method.Items.Add("Cash"); method.Items.Add("M-Pesa"); method.SelectedIndex=0; p.Children.Add(method);
            p.Children.Add(new TextBlock { Text="Cash received (KES) / M-Pesa reference",Margin=new Thickness(0,10,0,3) });
            p.Children.Add(amount); p.Children.Add(reference); p.Children.Add(verified); p.Children.Add(instructions);
            var ok=new Button { Content="Record payment",Padding=new Thickness(8),Margin=new Thickness(0,12,0,0) };
            p.Children.Add(ok); ok.Click+=(s,e)=>Submit();
            method.SelectionChanged+=(s,e)=>UpdateMode(); UpdateMode();
        }
        private void UpdateMode()
        {
            bool cash=method.SelectedIndex==0; amount.Visibility=cash?Visibility.Visible:Visibility.Collapsed;
            reference.Visibility=verified.Visibility=cash?Visibility.Collapsed:Visibility.Visible;
            instructions.Text=cash?"Enter cash received.":"Ask customer to pay the merchant Paybill/Till for KES "+(total/100m).ToString("N2")+". Verify the merchant's official confirmation before recording.";
        }
        private void Submit()
        {
            try
            {
                if(method.SelectedIndex==0)
                {
                    decimal v;
                    if(!decimal.TryParse(amount.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||v<0||decimal.Round(v,2)!=v) throw new ArgumentException("Enter valid cash received.");
                    Tender=checked((long)(v*100)); if(Tender<total) throw new ArgumentException("Insufficient cash.");
                    Method="cash";
                }
                else
                {
                    if(verified.IsChecked!=true||string.IsNullOrWhiteSpace(reference.Text)) throw new ArgumentException("Verify merchant confirmation and enter reference.");
                    Method="mpesa"; Reference=reference.Text.Trim(); Tender=total;
                }
                DialogResult=true;
            }
            catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
    }
}
