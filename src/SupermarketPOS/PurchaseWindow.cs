using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class PurchaseWindow : Window
    {
        private sealed class Entry
        {
            internal PurchaseService.Line Line;
            public string Description { get; set; }
        }
        internal PurchaseWindow(PosDatabase db,long user)
        {
            Title="Receive supplier invoice"; Width=560; Height=620;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var scroll=new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto }; Content=scroll;
            var panel=new StackPanel { Margin=new Thickness(20) }; scroll.Content=panel;
            panel.Children.Add(new TextBlock { Text="Receive supplier invoice",FontSize=22,FontWeight=FontWeights.Bold });
            Func<string,TextBox> field=label=>{ panel.Children.Add(new TextBlock { Text=label,Margin=new Thickness(0,8,0,2) }); var t=new TextBox(); panel.Children.Add(t); return t; };
            var supplier=field("Supplier name"); var reference=field("Invoice reference (unique per supplier)");
            panel.Children.Add(new TextBlock { Text="Product" });
            var product=new ComboBox { ItemsSource=new ProductRepository(db).Search(""),DisplayMemberPath="Name" }; panel.Children.Add(product);
            var quantity=field("Quantity received"); var cost=field("Unit cost (KES)");
            var entries=new List<Entry>();
            var add=new Button { Content="Add invoice line",Margin=new Thickness(0,10,0,0) }; panel.Children.Add(add);
            var list=new ListBox { Height=120,DisplayMemberPath="Description",Margin=new Thickness(0,8,0,0) }; panel.Children.Add(list);
            add.Click+=(s,e)=>{
                try {
                    var p=product.SelectedItem as Product; decimal q,c;
                    if(p==null||!p.Active||!decimal.TryParse(quantity.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out q)||q<=0||decimal.Round(q,3)!=q||
                       !decimal.TryParse(cost.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out c)||c<0||decimal.Round(c,2)!=c)
                        throw new ArgumentException("Select an active product and enter valid quantity and unit cost.");
                    if(entries.Exists(x=>x.Line.Product==p.Id)) throw new ArgumentException("Remove the existing line before adding this product again.");
                    var entry=new Entry { Line=new PurchaseService.Line { Product=p.Id,QuantityMilli=checked((long)(q*1000)),CostMinor=checked((long)(c*100)) }, Description=p.Name+" | "+q+" × KES "+c.ToString("0.00") };
                    entries.Add(entry); list.Items.Add(entry); quantity.Clear(); cost.Clear();
                } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
            };
            var remove=new Button { Content="Remove selected line" }; panel.Children.Add(remove);
            remove.Click+=(s,e)=>{ var entry=list.SelectedItem as Entry; if(entry!=null){ entries.Remove(entry); list.Items.Remove(entry); } };
            var save=new Button { Content="Receive entire invoice",Margin=new Thickness(0,12,0,0),Padding=new Thickness(8) }; panel.Children.Add(save);
            save.Click+=(s,e)=>{
                try {
                    var lines=entries.ConvertAll(x=>x.Line).ToArray();
                    new PurchaseService(db).ReceiveInvoice(user,supplier.Text,reference.Text,lines);
                    MessageBox.Show(this,"Invoice received."); DialogResult=true;
                } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
            };
        }
    }
}
