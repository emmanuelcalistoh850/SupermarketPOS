using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class RefundWindow : Window
    {
        internal RefundWindow(PosDatabase db,long user)
        {
            Title="Receipt refund"; Width=560; Height=620; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var scroll=new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto }; Content=scroll;
            var p=new StackPanel { Margin=new Thickness(16) }; scroll.Content=p;
            var service=new RefundService(db);
            p.Children.Add(new TextBlock { Text="Administrator only. Returned items go back to sellable stock.",TextWrapping=TextWrapping.Wrap });
            p.Children.Add(new TextBlock { Text="Original receipt number" }); var receipt=new TextBox(); p.Children.Add(receipt);
            var load=new Button { Content="Load refundable items",Margin=new Thickness(0,6,0,6) }; p.Children.Add(load);
            var items=new StackPanel(); p.Children.Add(items);
            var fields=new Dictionary<long,TextBox>(); string loaded=null;
            receipt.TextChanged+=(s,e)=> { loaded=null; fields.Clear(); items.Children.Clear(); };
            load.Click+=(s,e)=> {
                loaded=null; fields.Clear(); items.Children.Clear();
                try {
                    var lines=service.Available(receipt.Text);
                    if(lines.Count==0) { MessageBox.Show(this,"No refundable items found."); return; }
                    foreach(var line in lines) {
                        var row=new StackPanel { Margin=new Thickness(0,3,0,3) };
                        row.Children.Add(new TextBlock { Text=line.Name+" — remaining: "+(line.RemainingMilli/1000m).ToString(CultureInfo.InvariantCulture) });
                        var qty=new TextBox { Text="0" }; row.Children.Add(qty); items.Children.Add(row); fields.Add(line.Id,qty);
                    }
                    loaded=receipt.Text.Trim();
                } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
            };
            p.Children.Add(new TextBlock { Text="Enter quantity to return per item (0 = keep)." });
            p.Children.Add(new TextBlock { Text="Reason" }); var reason=new TextBox(); p.Children.Add(reason);
            p.Children.Add(new TextBlock { Text="M-Pesa refund reference (if applicable)" }); var reference=new TextBox(); p.Children.Add(reference);
            var confirm=new CheckBox { Content="M-Pesa refund confirmed by merchant" }; p.Children.Add(confirm);
            var go=new Button { Content="Record selected refund",Padding=new Thickness(8),Margin=new Thickness(0,12,0,0) }; p.Children.Add(go);
            go.Click+=(s,e)=> {
                try {
                    if(loaded==null||loaded!=receipt.Text.Trim()) throw new InvalidOperationException("Load the receipt first.");
                    var selection=new Dictionary<long,long>();
                    foreach(var field in fields) {
                        decimal qty;
                        if(!decimal.TryParse(field.Value.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out qty)||qty<0||qty*1000m!=decimal.Truncate(qty*1000m))
                            throw new ArgumentException("Enter non-negative quantities with at most three decimal places.");
                        if(qty>0) selection.Add(field.Key,checked((long)(qty*1000m)));
                    }
                    if(selection.Count==0) throw new ArgumentException("Select at least one quantity.");
                    if(MessageBox.Show(this,"Record refund and restore selected items to stock?","Confirm",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
                    service.Refund(user,loaded,reason.Text,confirm.IsChecked==true,reference.Text,selection);
                    MessageBox.Show(this,"Refund recorded."); Close();
                } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
            };
        }
    }
}
