using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    internal sealed class InventoryWindow : Window
    {
        private readonly InventoryRepository repo;
        private readonly PosDatabase db;
        private readonly DataGrid grid = new DataGrid();
        private readonly TextBox search = new TextBox();
        private readonly TextBox threshold = new TextBox { Text="5", Width=60 };
        private readonly CheckBox low = new CheckBox { Content="Low stock only", Margin=new Thickness(12,0,0,0) };
        private readonly TextBlock status = new TextBlock { Margin=new Thickness(0,10,0,0) };
        internal InventoryWindow(PosDatabase db,long userId,string role)
        {
            this.db=db; repo=new InventoryRepository(db);
            Title="Inventory"; Width=950; Height=600; MinWidth=650; MinHeight=400;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var root=new DockPanel { Margin=new Thickness(16) }; Content=root;
            var title=new TextBlock { Text="Inventory stock levels", FontSize=26, FontWeight=FontWeights.Bold,
                Foreground=new SolidColorBrush(Color.FromRgb(23,77,131)), Margin=new Thickness(0,0,0,12) };
            DockPanel.SetDock(title,Dock.Top); root.Children.Add(title);
            var filters=new StackPanel { Orientation=Orientation.Horizontal, Margin=new Thickness(0,0,0,10) };
            DockPanel.SetDock(filters,Dock.Top); root.Children.Add(filters);
            search.Width=210; search.ToolTip="Search name, SKU or barcode"; filters.Children.Add(search);
            filters.Children.Add(new TextBlock { Text="  Low threshold: ", VerticalAlignment=VerticalAlignment.Center });
            filters.Children.Add(threshold); filters.Children.Add(low);
            var refresh=new Button { Content="Refresh", Margin=new Thickness(12,0,0,0), Padding=new Thickness(8,3,8,3) };
            filters.Children.Add(refresh); refresh.Click+=(s,e)=>Refresh();
            var history=new Button { Content="Movement history", Margin=new Thickness(8,0,0,0), Padding=new Thickness(8,3,8,3) };
            filters.Children.Add(history); history.Click+=(s,e)=>ShowHistory();
            if(role=="admin")
            {
                var adjust=new Button { Content="Adjust selected", Margin=new Thickness(8,0,0,0), Padding=new Thickness(8,3,8,3) };
                filters.Children.Add(adjust);
                adjust.Click+=(s,e)=> { var item=grid.SelectedItem as StockItem; if(item!=null && new AdjustmentWindow(db,userId,item) { Owner=this }.ShowDialog()==true) Refresh(); };
            }
            DockPanel.SetDock(status,Dock.Bottom); root.Children.Add(status);
            grid.AutoGenerateColumns=false; grid.IsReadOnly=true;
            grid.Columns.Add(new DataGridTextColumn { Header="SKU", Binding=new Binding("Sku") });
            grid.Columns.Add(new DataGridTextColumn { Header="Product", Binding=new Binding("Name"), Width=new DataGridLength(1,DataGridLengthUnitType.Star) });
            grid.Columns.Add(new DataGridTextColumn { Header="Unit", Binding=new Binding("Unit") });
            grid.Columns.Add(new DataGridTextColumn { Header="Stock", Binding=new Binding("Quantity") });
            root.Children.Add(grid);
            search.TextChanged+=(s,e)=>Refresh(); threshold.TextChanged+=(s,e)=>Refresh();
            low.Checked+=(s,e)=>Refresh(); low.Unchecked+=(s,e)=>Refresh(); Refresh();
        }
        private void ShowHistory()
        {
            var table=new DataGrid { IsReadOnly=true, AutoGenerateColumns=true, ItemsSource=new MovementRepository(db).Recent() };
            new Window { Owner=this, Title="Recent movements (UTC, latest 500)", Width=850, Height=500, Content=table, WindowStartupLocation=WindowStartupLocation.CenterOwner }.ShowDialog();
        }
        private void Refresh()
        {
            decimal limit;
            if (!decimal.TryParse(threshold.Text,out limit) || limit<0)
            { status.Text="Enter a non-negative low-stock threshold."; return; }
            var all=repo.GetStock(search.Text);
            var visible=new System.Collections.Generic.List<StockItem>();
            int count=0;
            foreach(var item in all)
            {
                bool isLow=item.Quantity<=limit;
                if(isLow) count++;
                if(low.IsChecked!=true || isLow) visible.Add(item);
            }
            grid.ItemsSource=visible;
            status.Text=visible.Count+" products displayed | "+count+" at or below threshold";
        }
    }
}
