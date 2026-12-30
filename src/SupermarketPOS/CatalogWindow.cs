using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    // Adapted from RovaPOS's blue navigation / modular management layout.
    internal sealed class CatalogWindow : Window
    {
        private readonly ProductRepository repo;
        private readonly DataGrid grid = new DataGrid();
        private readonly TextBox search = new TextBox(), sku = new TextBox(), barcode = new TextBox(),
            name = new TextBox(), unit = new TextBox(), price = new TextBox(), cost = new TextBox();
        private readonly CheckBox active = new CheckBox { Content = "Active", IsChecked = true };
        private long selectedId;
        private readonly ComboBox category=new ComboBox { DisplayMemberPath="Name" };
        internal CatalogWindow(PosDatabase db)
        {
            repo = new ProductRepository(db);
            category.ItemsSource=new CategoryReports(db).Categories(); category.SelectedIndex=0;
            Title = "Product catalog"; Width = 960; Height = 620; MinWidth = 700; MinHeight = 450;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(243,245,247));
            var root = new DockPanel { Margin = new Thickness(16) };
            Content = root;
            var header = new TextBlock { Text = "Product catalog", FontSize = 26, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(23,77,131)), Margin = new Thickness(0,0,0,12) };
            DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
            var form = new StackPanel { Width = 240, Margin = new Thickness(12,0,0,0) };
            DockPanel.SetDock(form, Dock.Right); root.Children.Add(form);
            Field(form,"SKU",sku); Field(form,"Barcode (optional)",barcode); Field(form,"Product name",name);
            Field(form,"Unit",unit); Field(form,"Selling price (KES)",price); Field(form,"Cost (KES)",cost);
            form.Children.Add(new TextBlock { Text="Category" }); form.Children.Add(category);
            form.Children.Add(active);
            var save = new Button { Content="Save product", Margin=new Thickness(0,12,0,4), Padding=new Thickness(8) };
            save.Click += (s,e) => Save(); form.Children.Add(save);
            var fresh = new Button { Content="New product", Padding=new Thickness(8) };
            fresh.Click += (s,e) => Clear(); form.Children.Add(fresh);
            var left = new DockPanel();
            root.Children.Add(left);
            search.Margin = new Thickness(0,0,0,8);
            search.ToolTip = "Search by name, SKU or barcode";
            DockPanel.SetDock(search,Dock.Top); left.Children.Add(search);
            grid.AutoGenerateColumns=false; grid.IsReadOnly=true; grid.SelectionMode=DataGridSelectionMode.Single;
            grid.Columns.Add(new DataGridTextColumn { Header="SKU", Binding=new Binding("Sku") });
            grid.Columns.Add(new DataGridTextColumn { Header="Name", Binding=new Binding("Name"), Width=new DataGridLength(1,DataGridLengthUnitType.Star) });
            grid.Columns.Add(new DataGridTextColumn { Header="Barcode", Binding=new Binding("Barcode") });
            grid.Columns.Add(new DataGridTextColumn { Header="Unit", Binding=new Binding("Unit") });
            grid.Columns.Add(new DataGridTextColumn { Header="Price (KES)", Binding=new Binding("PriceMinor") { Converter=new MinorConverter() } });
            grid.Columns.Add(new DataGridCheckBoxColumn { Header="Active", Binding=new Binding("Active") });
            left.Children.Add(grid);
            search.TextChanged += (s,e) => Refresh();
            grid.SelectionChanged += (s,e) => Load(grid.SelectedItem as Product);
            Clear(); Refresh();
        }
        private static void Field(Panel panel,string label,TextBox input)
        {
            panel.Children.Add(new TextBlock { Text=label, Margin=new Thickness(0,5,0,2) });
            input.Padding=new Thickness(5); panel.Children.Add(input);
        }
        private void Refresh() { grid.ItemsSource=repo.Search(search.Text); }
        private void Clear()
        {
            grid.SelectedItem=null; selectedId=0; sku.Text=""; barcode.Text=""; name.Text="";
            category.SelectedIndex=0; unit.Text="each"; price.Text="0.00"; cost.Text="0.00"; active.IsChecked=true;
        }
        private void Load(Product p)
        {
            if (p==null) return;
            category.SelectedIndex=0; foreach(StaffChoice c in category.Items) if(c.Id==p.CategoryId) category.SelectedItem=c;
            selectedId=p.Id; sku.Text=p.Sku; barcode.Text=p.Barcode; name.Text=p.Name; unit.Text=p.Unit;
            price.Text=(p.PriceMinor/100m).ToString("0.00",CultureInfo.InvariantCulture);
            cost.Text=(p.CostMinor/100m).ToString("0.00",CultureInfo.InvariantCulture); active.IsChecked=p.Active;
        }
        private static long Money(string value)
        {
            decimal amount;
            if (!decimal.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out amount) ||
                amount<0 || decimal.Round(amount,2)!=amount) throw new ArgumentException("Enter non-negative amounts with at most two decimal places.");
            return checked((long)(amount*100m));
        }
        private void Save()
        {
            try
            {
                repo.Save(new Product { Id=selectedId,Sku=sku.Text,Barcode=barcode.Text,Name=name.Text,Unit=unit.Text,
                    CategoryId=(category.SelectedItem as StaffChoice)?.Id==0?(long?)null:(category.SelectedItem as StaffChoice)?.Id,
                    PriceMinor=Money(price.Text),CostMinor=Money(cost.Text),Active=active.IsChecked==true });
                Clear(); Refresh();
            }
            catch (Exception ex) { MessageBox.Show(this,"Could not save product. Check required fields and duplicate SKU/barcode.\n"+ex.Message,"Catalog",MessageBoxButton.OK,MessageBoxImage.Warning); }
        }
        private sealed class MinorConverter : IValueConverter
        {
            public object Convert(object value,Type targetType,object parameter,CultureInfo culture)
            { return ((long)value/100m).ToString("0.00",CultureInfo.InvariantCulture); }
            public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture) { throw new NotSupportedException(); }
        }
    }
}
