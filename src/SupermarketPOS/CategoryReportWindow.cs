using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;
using System.Collections.Generic;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class CategoryReportWindow : Window
    {
        private readonly CategoryReports reports;
        private readonly long user;
        private readonly DataGrid grid=new DataGrid { IsReadOnly=true, AutoGenerateColumns=false, SelectionMode=DataGridSelectionMode.Single };
        private readonly TextBox threshold=new TextBox { Text="5",Width=70 };
        private readonly ComboBox staff=new ComboBox { Width=160,DisplayMemberPath="Name" };
        private readonly TextBlock status=new TextBlock { Margin=new Thickness(0,8,0,0),TextWrapping=TextWrapping.Wrap };
        internal CategoryReportWindow(PosDatabase db,long userId)
        {
            user=userId; reports=new CategoryReports(db);
            Title="Inventory by category"; Width=1000; Height=620; WindowStartupLocation=WindowStartupLocation.CenterOwner;
            AddColumn("Category","Category"); AddColumn("Responsible","Owner"); AddColumn("Products","Products");
            AddColumn("Out of stock","OutOfStock"); AddColumn("Low stock","LowStock");
            AddColumn("Cost (KES)","CostValue","N2"); AddColumn("Retail (KES)","RetailValue","N2");
            var root=new DockPanel { Margin=new Thickness(16) }; Content=root;
            var top=new StackPanel(); DockPanel.SetDock(top,Dock.Top); root.Children.Add(top);
            top.Children.Add(new TextBlock { Text="Category stock report",FontSize=25,FontWeight=FontWeights.Bold });
            top.Children.Add(new TextBlock { Text="Current active products | Values in KES at current catalog prices",Margin=new Thickness(0,4,0,10) });
            var bar=new StackPanel { Orientation=Orientation.Horizontal }; top.Children.Add(bar);
            bar.Children.Add(new TextBlock { Text="Low threshold: ",VerticalAlignment=VerticalAlignment.Center }); bar.Children.Add(threshold);
            var refresh=new Button { Content="Refresh",Padding=new Thickness(10,4,10,4),Margin=new Thickness(8,0,0,0) };
            bar.Children.Add(refresh); refresh.Click+=(s,e)=>Refresh();
            bar.Children.Add(new TextBlock { Text="  Responsible staff: ",VerticalAlignment=VerticalAlignment.Center }); bar.Children.Add(staff);
            staff.ItemsSource=reports.Staff(); staff.SelectedIndex=0;
            var assign=new Button { Content="Assign selected category",Padding=new Thickness(8,4,8,4),Margin=new Thickness(8,0,0,0) };
            bar.Children.Add(assign); assign.Click+=(s,e)=>Assign();
            var create=new Button { Content="New category",Padding=new Thickness(8,4,8,4),Margin=new Thickness(8,0,0,0) };
            bar.Children.Add(create); create.Click+=(s,e)=>CreateCategory();
            var detail=new Button { Content="View products",Padding=new Thickness(8,4,8,4),Margin=new Thickness(8,0,0,0) };
            bar.Children.Add(detail); detail.Click+=(s,e)=>Details();
            var export=new Button { Content="Export CSV",Padding=new Thickness(8,4,8,4),Margin=new Thickness(8,0,0,0) };
            bar.Children.Add(export); export.Click+=(s,e)=>Export();
            DockPanel.SetDock(status,Dock.Bottom); root.Children.Add(status); root.Children.Add(grid); Refresh();
        }
        private void AddColumn(string title,string property,string format=null)
        {
            var binding=new Binding(property); if(format!=null) binding.StringFormat=format;
            grid.Columns.Add(new DataGridTextColumn { Header=title,Binding=binding });
        }
        private static string Csv(string value)
        {
            // Prevent spreadsheet applications interpreting text as formulas.
            value=value??"";
            if(value.Length>0 && "=+-@\\t\\r".IndexOf(value[0])>=0) value="'"+value;
            return "\""+value.Replace("\"","\"\"")+"\"";
        }
        private void Export()
        {
            var rows=grid.ItemsSource as List<CategoryStock>; if(rows==null) return;
            var file=new SaveFileDialog { Filter="CSV report (*.csv)|*.csv",FileName="category-stock-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv" };
            if(file.ShowDialog(this)!=true) return;
            try
            {
                var b=new StringBuilder("Category,Responsible,Products,OutOfStock,LowStock,CostKES,RetailKES\r\n");
                foreach(var r in rows)
                    b.AppendLine(string.Join(",",new[]{Csv(r.Category),Csv(r.Owner),r.Products.ToString(CultureInfo.InvariantCulture),
                        r.OutOfStock.ToString(CultureInfo.InvariantCulture),r.LowStock.ToString(CultureInfo.InvariantCulture),
                        r.CostValue.ToString("0.00",CultureInfo.InvariantCulture),r.RetailValue.ToString("0.00",CultureInfo.InvariantCulture)}));
                File.WriteAllText(file.FileName,b.ToString(),new UTF8Encoding(true));
                MessageBox.Show(this,"Report exported.");
            } catch(Exception ex) { MessageBox.Show(this,"Export failed: "+ex.Message); }
        }
        private void Refresh()
        {
            decimal n;
            if(!decimal.TryParse(threshold.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||n<0||n>1000000)
            { status.Text="Enter a valid non-negative threshold."; return; }
            try {
                var rows=reports.Read(n); grid.ItemsSource=rows;
                decimal cost=0,retail=0; int count=0;
                foreach(var r in rows) { cost+=r.CostValue; retail+=r.RetailValue; count+=r.Products; }
                status.Text="Active products: "+count+" | Cost value: KES "+cost.ToString("N2")+" | Retail value: KES "+retail.ToString("N2")+
                    " | Low = positive stock at or below threshold; out of stock = zero or negative. Uncategorized cannot be assigned.";
            } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
        private void Details()
        {
            var row=grid.SelectedItem as CategoryStock; if(row==null) return;
            var table=new DataGrid { IsReadOnly=true,AutoGenerateColumns=false,ItemsSource=reports.Products(row.CategoryId) };
            table.Columns.Add(new DataGridTextColumn { Header="SKU",Binding=new Binding("Sku") });
            table.Columns.Add(new DataGridTextColumn { Header="Product",Binding=new Binding("Name") });
            table.Columns.Add(new DataGridTextColumn { Header="Unit",Binding=new Binding("Unit") });
            table.Columns.Add(new DataGridTextColumn { Header="Stock",Binding=new Binding("Quantity") });
            new Window { Owner=this,Title="Stock: "+row.Category,Width=700,Height=480,Content=table,WindowStartupLocation=WindowStartupLocation.CenterOwner }.ShowDialog();
        }
        private void CreateCategory()
        {
            var dialog=new Window { Owner=this,Title="New category",Width=360,Height=160,WindowStartupLocation=WindowStartupLocation.CenterOwner };
            var panel=new StackPanel { Margin=new Thickness(12) }; dialog.Content=panel;
            panel.Children.Add(new TextBlock { Text="Category name" });
            var name=new TextBox(); panel.Children.Add(name);
            var save=new Button { Content="Create",Margin=new Thickness(0,8,0,0) }; panel.Children.Add(save);
            save.Click+=(s,e)=> { try { reports.CreateCategory(user,name.Text); dialog.DialogResult=true; } catch(Exception ex) { MessageBox.Show(dialog,ex.Message); } };
            if(dialog.ShowDialog()==true) Refresh();
        }
        private void Assign()
        {
            var row=grid.SelectedItem as CategoryStock; var person=staff.SelectedItem as StaffChoice;
            if(row==null||person==null||row.CategoryId==0) { MessageBox.Show(this,"Select a named category and staff member."); return; }
            try { reports.Assign(user,row.CategoryId,person.Id); Refresh(); }
            catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
    }
}
