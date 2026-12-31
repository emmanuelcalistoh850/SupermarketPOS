using System;
using System.Text;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    internal static class ReceiptPrinter
    {
        internal static void Show(Window owner,SaleResult sale,string method,string reference)
        {
            var b=new StringBuilder();
            b.AppendLine("DEVITAS SUPERMARKET");
            b.AppendLine("Receipt: "+sale.Receipt);
            b.AppendLine("Date: "+DateTime.Parse(sale.CreatedUtc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind).ToLocalTime().ToString("dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture));
            b.AppendLine("Served by: "+sale.Cashier);
            b.AppendLine(new string('-',32));
            foreach(var line in sale.Lines)
            {
                b.AppendLine(line.Name+" x "+line.Quantity);
                b.AppendLine("  "+(line.UnitPriceMinor/100m).ToString("N2")+"  =  "+(line.TotalMinor/100m).ToString("N2"));
            }
            b.AppendLine(new string('-',32));
            if(sale.DiscountMinor!=0) b.AppendLine("Discount: KES "+(sale.DiscountMinor/100m).ToString("N2"));
            b.AppendLine("TOTAL: KES "+(sale.TotalMinor/100m).ToString("N2"));
            if(sale.TaxMinor!=0) {
                // Sales made before this change had tax added on top of the lines.
                long gross=0; foreach(var line in sale.Lines) gross+=line.TotalMinor;
                string label=gross-sale.DiscountMinor==sale.TotalMinor?"VAT included: KES ":"Tax added: KES ";
                b.AppendLine(label+(sale.TaxMinor/100m).ToString("N2"));
            }
            if(sale.CashMinor>0) {
                b.AppendLine("Cash: KES "+(sale.CashMinor/100m).ToString("N2"));
                b.AppendLine("Received: KES "+((sale.TenderMinor-sale.MpesaMinor)/100m).ToString("N2"));
                b.AppendLine("Change: KES "+(sale.ChangeMinor/100m).ToString("N2"));
            }
            if(sale.MpesaMinor>0) {
                b.AppendLine("M-Pesa: KES "+(sale.MpesaMinor/100m).ToString("N2"));
                b.AppendLine("Reference: "+sale.PaymentReference);
            }
            b.AppendLine("Thank you for shopping with us.");
            string body=b.ToString();
            var w=new Window { Owner=owner,Title="Sale completed",Width=500,Height=540,WindowStartupLocation=WindowStartupLocation.CenterOwner };
            var p=new DockPanel { Margin=new Thickness(16) }; w.Content=p;
            var buttons=new StackPanel { Orientation=Orientation.Horizontal };
            DockPanel.SetDock(buttons,Dock.Bottom); p.Children.Add(buttons);
            var print=new Button { Content="Print receipt",Padding=new Thickness(8),Margin=new Thickness(0,8,8,0) }; buttons.Children.Add(print);
            var close=new Button { Content="Close",Padding=new Thickness(8),Margin=new Thickness(0,8,0,0) }; buttons.Children.Add(close);
            var scroll=new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
            p.Children.Add(scroll); scroll.Content=new TextBlock { Text=body,TextWrapping=TextWrapping.Wrap,FontFamily=new System.Windows.Media.FontFamily("Consolas"),FontSize=14 };
            print.Click+=(s,e)=> {
                try {
                    var dialog=new PrintDialog();
                    if(dialog.ShowDialog()==true) {
                        var doc=new FlowDocument(new Paragraph(new Run(body))) { PageWidth=dialog.PrintableAreaWidth,PageHeight=dialog.PrintableAreaHeight,ColumnWidth=dialog.PrintableAreaWidth,PagePadding=new Thickness(48),FontSize=12,FontFamily=new System.Windows.Media.FontFamily("Consolas") };
                        dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,"Receipt "+sale.Receipt);
                    }
                } catch(Exception ex) { MessageBox.Show(w,"Printing failed. Sale remains recorded. "+ex.Message); }
            };
            close.Click+=(s,e)=>w.Close();
            w.ShowDialog();
        }
    }
}
