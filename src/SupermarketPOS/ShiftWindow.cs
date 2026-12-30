using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class ShiftWindow : Window
    {
        private readonly ShiftService shifts;
        private readonly ReceiptHistory history;
        private readonly long user;
        private readonly TextBlock summary=new TextBlock { TextWrapping=TextWrapping.Wrap, FontSize=16 };
        private readonly TextBox counted=new TextBox();
        private readonly ListBox receipts=new ListBox { DisplayMemberPath="Display" };
        internal ShiftWindow(PosDatabase db,long user)
        {
            this.user=user; shifts=new ShiftService(db); history=new ReceiptHistory(db);
            Title="Shift reconciliation and receipts"; Width=760; Height=580; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var p=new DockPanel { Margin=new Thickness(16) }; Content=p;
            var top=new StackPanel(); DockPanel.SetDock(top,Dock.Top); p.Children.Add(top);
            top.Children.Add(new TextBlock { Text="Shift reconciliation",FontSize=24,FontWeight=FontWeights.Bold });
            top.Children.Add(summary);
            top.Children.Add(new TextBlock { Text="Counted cash (KES)",Margin=new Thickness(0,8,0,0) });
            top.Children.Add(counted);
            var close=new Button { Content="Close shift",Padding=new Thickness(8),Margin=new Thickness(0,6,0,8) };
            top.Children.Add(close); close.Click+=(s,e)=>CloseShift();
            top.Children.Add(new TextBlock { Text="Your recent receipts (latest 100)",FontWeight=FontWeights.Bold });
            var reprint=new Button { Content="View / reprint selected receipt",Padding=new Thickness(8) };
            DockPanel.SetDock(reprint,Dock.Bottom); p.Children.Add(reprint);
            reprint.Click+=(s,e)=>Reprint(); p.Children.Add(receipts); Refresh();
        }
        private void Refresh()
        {
            try { var s=shifts.Summary(user); summary.Text="Opening: "+Money(s.Opening)+" | Cash sales: "+Money(s.Cash)+" | M-Pesa: "+Money(s.Mpesa)+" | Expected cash: "+Money(s.ExpectedCash)+" | Sales: "+s.SalesCount; }
            catch(InvalidOperationException) { summary.Text="No open shift."; }
            receipts.ItemsSource=history.Recent(user);
        }
        private static string Money(long n) { return "KES "+(n/100m).ToString("N2"); }
        private void CloseShift()
        {
            try {
                decimal v;
                if(!decimal.TryParse(counted.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||v<0||decimal.Round(v,2)!=v)
                    throw new ArgumentException("Enter counted cash in KES, e.g. 1500.00.");
                long n=checked((long)(v*100));
                if(MessageBox.Show(this,"Close this shift? This cannot be undone.","Confirm",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
                long variance=shifts.Close(user,n); MessageBox.Show(this,"Shift closed. Cash variance: "+Money(variance)); counted.Clear(); Refresh();
            } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
        private void Reprint()
        {
            var entry=receipts.SelectedItem as ReceiptEntry; if(entry==null) return;
            try { ReceiptPrinter.Show(this,history.Load(user,entry.Receipt),entry.Method,entry.Reference); }
            catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
    }
}
