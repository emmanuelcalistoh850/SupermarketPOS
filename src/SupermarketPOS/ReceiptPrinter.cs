using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Controls.Primitives;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    internal static class ReceiptPrinter
    {
        internal static void Show(Window owner,SaleResult sale,string method,string reference)
        {
            string body="SUPERMARKET POS\nReceipt: "+sale.Receipt+"\nTotal: KES "+(sale.TotalMinor/100m).ToString("N2")+"\nPayment: "+method+
                (method=="cash"?"\nChange: KES "+(sale.ChangeMinor/100m).ToString("N2"):"\nReference: "+reference);
            var w=new Window { Owner=owner,Title="Sale completed",Width=440,Height=300,WindowStartupLocation=WindowStartupLocation.CenterOwner };
            var p=new StackPanel { Margin=new Thickness(16) }; w.Content=p;
            p.Children.Add(new TextBlock { Text=body,TextWrapping=TextWrapping.Wrap,FontSize=15 });
            var print=new Button { Content="Print receipt",Margin=new Thickness(0,12,0,0),Padding=new Thickness(8) }; p.Children.Add(print);
            print.Click+=(s,e)=> {
                try {
                    var dialog=new PrintDialog();
                    if(dialog.ShowDialog()==true) {
                        var doc=new FlowDocument(new Paragraph(new Run(body))) { PagePadding=new Thickness(20),FontSize=12 };
                        dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,"Receipt "+sale.Receipt);
                    }
                } catch(Exception ex) { MessageBox.Show(w,"Printing failed. Sale remains recorded. "+ex.Message); }
            };
            var close=new Button { Content="Close",Margin=new Thickness(0,8,0,0) }; p.Children.Add(close); close.Click+=(s,e)=>w.Close();
            w.ShowDialog();
        }
    }
}
