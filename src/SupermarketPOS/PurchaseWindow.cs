using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class PurchaseWindow : Window
    {
        internal PurchaseWindow(PosDatabase db,long user)
        {
            Title="Receive supplier stock"; Width=460; Height=490;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var panel=new StackPanel { Margin=new Thickness(20) }; Content=panel;
            panel.Children.Add(new TextBlock { Text="Receive supplier stock",FontSize=22,FontWeight=FontWeights.Bold });
            var products=new ProductRepository(db).Search("");
            panel.Children.Add(new TextBlock { Text="Product (select from first 500 catalog entries)" });
            var product=new ComboBox { ItemsSource=products,DisplayMemberPath="Name" }; panel.Children.Add(product);
            Func<string,TextBox> field=label=>{ panel.Children.Add(new TextBlock { Text=label,Margin=new Thickness(0,8,0,2) }); var t=new TextBox(); panel.Children.Add(t); return t; };
            var supplier=field("Supplier name"); var reference=field("Delivery reference (unique per supplier)");
            var quantity=field("Quantity received"); var cost=field("Unit cost (KES)");
            var save=new Button { Content="Receive stock",Margin=new Thickness(0,16,0,0),Padding=new Thickness(8) }; panel.Children.Add(save);
            save.Click+=(s,e)=>{
                try {
                    var p=product.SelectedItem as Product; decimal q,c;
                    if(p==null || !p.Active || !decimal.TryParse(quantity.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out q) || q<=0 || decimal.Round(q,3)!=q ||
                       !decimal.TryParse(cost.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out c) || c<0 || decimal.Round(c,2)!=c)
                        throw new ArgumentException("Select an active product and enter valid quantity and unit cost.");
                    new PurchaseService(db).Receive(user,p.Id,supplier.Text,reference.Text,checked((long)(q*1000)),checked((long)(c*100)));
                    MessageBox.Show(this,"Stock received."); DialogResult=true;
                } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
            };
        }
    }
}
