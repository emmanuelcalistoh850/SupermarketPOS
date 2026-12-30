using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class AdjustmentWindow : Window
    {
        internal AdjustmentWindow(PosDatabase db,long userId,StockItem item)
        {
            Title="Stock adjustment"; Width=400; Height=290; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var p=new StackPanel { Margin=new Thickness(16) }; Content=p;
            p.Children.Add(new TextBlock { Text=item.Name+" | Current: "+item.Quantity,FontSize=18,FontWeight=FontWeights.Bold });
            p.Children.Add(new TextBlock { Text="Quantity change (+/-; up to 3 decimals)" }); var qty=new TextBox(); p.Children.Add(qty);
            p.Children.Add(new TextBlock { Text="Reason" }); var reason=new TextBox(); p.Children.Add(reason);
            var save=new Button { Content="Apply adjustment",Margin=new Thickness(0,12,0,0) }; p.Children.Add(save);
            save.Click+=(s,e)=> {
                try {
                    decimal q;
                    if(!decimal.TryParse(qty.Text,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out q)||decimal.Round(q,3)!=q) throw new ArgumentException("Invalid quantity.");
                    new StockService(db).Adjust(item.ProductId,userId,checked((long)(q*1000)),reason.Text);
                    DialogResult=true;
                } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
            };
        }
    }
}
