using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    // Shop-style cashier workspace adapted from RovaPOS; no sale is posted here.
    internal sealed class CashierWindow : Window
    {
        private readonly ProductRepository products;
        private readonly SaleService sales;
        private readonly long userId;
        private readonly PosDatabase database;
        private readonly ObservableCollection<CartLine> cart = new ObservableCollection<CartLine>();
        private readonly TextBox search = new TextBox();
        private readonly ListBox results = new ListBox();
        private readonly DataGrid basket = new DataGrid();
        private readonly TextBlock total = new TextBlock();
        private readonly TextBlock status = new TextBlock();
        internal sealed class CartLine
        {
            public Product Product { get; set; }
            public string Name { get { return Product.Name; } }
            public string Sku { get { return Product.Sku; } }
            public long Quantity { get; set; }
            public string Price { get { return Money(Product.PriceMinor); } }
            public string Amount { get { return Money(checked(Product.PriceMinor * Quantity)); } }
        }
        private static string Money(long minor) { return "KES " + (minor / 100m).ToString("N2"); }
        internal CashierWindow(PosDatabase db,long userId)
        {
            database=db; products = new ProductRepository(db); this.userId=userId; sales=new SaleService(db);
            Title = "Cashier | Devitas Supermarket"; Width = 1000; Height = 650;
            MinWidth = 720; MinHeight = 480; WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var root = new DockPanel { Margin = new Thickness(18) };
            Content = root;
            var heading = new TextBlock { Text = "DEVITAS  /  Cashier workspace", FontSize = 24, Foreground=System.Windows.Media.Brushes.White, Background=System.Windows.Media.Brushes.DarkBlue, Padding=new Thickness(14,10,14,10), FontWeight = FontWeights.Bold, Margin = new Thickness(0,0,0,12) };
            DockPanel.SetDock(heading, Dock.Top); root.Children.Add(heading);
            var footer = new StackPanel();
            DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
            total.FontSize = 24; total.FontWeight = FontWeights.Bold; footer.Children.Add(total);
            status.TextWrapping = TextWrapping.Wrap; footer.Children.Add(status);
            var actions = new WrapPanel { Margin = new Thickness(0,8,0,0) }; footer.Children.Add(actions);
            AddButton(actions, "Increase", () => Change(1));
            AddButton(actions, "Decrease", () => Change(-1));
            AddButton(actions, "Remove", () => Change(-long.MaxValue));
            AddButton(actions, "Clear cart", () => { if (cart.Count>0 && MessageBox.Show(this,"Clear the current cart?","Cashier",MessageBoxButton.YesNo)==MessageBoxResult.Yes) { cart.Clear(); RefreshCart(); } });
            AddButton(actions, "Open shift", OpenShift);
            AddButton(actions, "Hold cart", Hold);
            AddButton(actions, "Resume cart", Resume);
            AddButton(actions, "Refund", Refund);
            AddButton(actions, "Checkout", Checkout);
            AddButton(actions, "Shift / receipts", () => new ShiftWindow(database,userId) { Owner=this }.ShowDialog());
            AddButton(actions, "Close", Close);
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2,GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3,GridUnitType.Star) });
            root.Children.Add(grid);
            var left = new DockPanel { Margin = new Thickness(0,0,12,0) }; grid.Children.Add(left);
            var label = new TextBlock { Text="Find product / scan barcode", FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,0,0,6) };
            DockPanel.SetDock(label,Dock.Top); left.Children.Add(label);
            search.Margin = new Thickness(0,0,0,8); DockPanel.SetDock(search,Dock.Top); left.Children.Add(search);
            var add = new Button { Content="Add selected product", Padding=new Thickness(8), Margin=new Thickness(0,0,0,8) };
            DockPanel.SetDock(add,Dock.Bottom); left.Children.Add(add); add.Click += (s,e)=>AddSelected();
            results.DisplayMemberPath="Name"; left.Children.Add(results);
            search.TextChanged += (s,e)=>RefreshProducts();
            search.KeyDown += (s,e)=> { if(e.Key==System.Windows.Input.Key.Enter) { AddCode(); e.Handled=true; } };
            results.MouseDoubleClick += (s,e)=>AddSelected();
            var right = new DockPanel(); Grid.SetColumn(right,1); grid.Children.Add(right);
            var cartLabel = new TextBlock { Text="Current cart", FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,0,0,6) };
            DockPanel.SetDock(cartLabel,Dock.Top); right.Children.Add(cartLabel);
            basket.IsReadOnly=true; basket.AutoGenerateColumns=false; basket.CanUserAddRows=false;
            basket.Columns.Add(new DataGridTextColumn { Header="Product", Binding=new System.Windows.Data.Binding("Name"), Width=new DataGridLength(1,DataGridLengthUnitType.Star) });
            basket.Columns.Add(new DataGridTextColumn { Header="Qty", Binding=new System.Windows.Data.Binding("Quantity") });
            basket.Columns.Add(new DataGridTextColumn { Header="Price", Binding=new System.Windows.Data.Binding("Price") });
            basket.Columns.Add(new DataGridTextColumn { Header="Total", Binding=new System.Windows.Data.Binding("Amount") });
            basket.ItemsSource=cart; right.Children.Add(basket);
            RefreshProducts(); RefreshCart(); Loaded += (s,e)=>search.Focus();
        }
        private void AddButton(Panel panel,string label,Action action)
        {
            var b=new Button { Content=label, Padding=new Thickness(12,6,12,6), Margin=new Thickness(0,0,6,4) };
            if(label=="Checkout") { b.Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(214,40,57)); b.BorderBrush=b.Background; b.FontWeight=FontWeights.Bold; }
            b.Click+=(s,e)=>action(); panel.Children.Add(b);
        }
        private void RefreshProducts()
        {
            try
            {
                var q=search.Text.Trim();
                var list=products.Search(q).Where(p=>p.Active).ToList();
                results.ItemsSource=list;
                if(list.Count>0) results.SelectedIndex=0;
            }
            catch(Exception ex) { status.Text="Product lookup failed: "+ex.Message; }
        }
        private void AddCode()
        {
            try
            {
                var p=products.FindExactCode(search.Text);
                if(p==null) { status.Text="Code not found. Select a product from search results to add it."; return; }
                AddProduct(p);
            }
            catch(Exception ex) { status.Text="Product lookup failed: "+ex.Message; }
        }
        private void AddSelected()
        {
            var p=results.SelectedItem as Product;
            if(p!=null) AddProduct(p);
        }
        private void AddProduct(Product p)
        {
            var line=cart.FirstOrDefault(x=>x.Product.Id==p.Id);
            if(line==null) cart.Add(new CartLine { Product=p, Quantity=1 });
            else { line.Quantity=checked(line.Quantity+1); basket.Items.Refresh(); }
            RefreshCart(); search.Clear(); search.Focus();
        }
        private void Change(long delta)
        {
            var line=basket.SelectedItem as CartLine; if(line==null) return;
            if(delta==-long.MaxValue || line.Quantity+delta<=0) cart.Remove(line);
            else line.Quantity=checked(line.Quantity+delta);
            basket.Items.Refresh(); RefreshCart();
        }
        private void OpenShift()
        {
            try
            {
                var dialog=new OpeningCashWindow { Owner=this };
                if(dialog.ShowDialog()!=true) return;
                sales.OpenShift(userId,dialog.Amount); status.Text="Shift opened.";
            }
            catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
        private System.Collections.Generic.List<SaleItem> Items()
        {
            return cart.Select(x=>new SaleItem { ProductId=x.Product.Id,Quantity=x.Quantity,ExpectedPriceMinor=x.Product.PriceMinor }).ToList();
        }
        private void Hold()
        {
            try { new HeldCartService(database).Hold(userId,Items()); cart.Clear(); RefreshCart(); status.Text="Cart held."; }
            catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
        private void Resume()
        {
            if(cart.Count!=0) { MessageBox.Show(this,"Clear or hold the current cart first."); return; }
            try {
                var items=new HeldCartService(database).Resume(userId);
                foreach(var x in items) cart.Add(new CartLine { Product=products.Get(x.ProductId),Quantity=x.Quantity });
                RefreshCart(); status.Text="Held cart resumed.";
            } catch(Exception ex) { MessageBox.Show(this,ex.Message); }
        }
        private void Refund()
        {
            new RefundWindow(database,userId) { Owner=this }.ShowDialog();
        }
        private void Checkout()
        {
            if(cart.Count==0) return;
            try
            {
                var settings=new CheckoutSettings(database);
                int discount=settings.Rate("discount_bps"), tax=settings.Rate("tax_bps");
                if(discount>0 && MessageBox.Show(this,"Apply configured discount?","Discount",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) discount=0;
                long subtotal=cart.Sum(x=>checked(x.Product.PriceMinor*x.Quantity));
                long reduction=(long)decimal.Round(subtotal*(decimal)discount/10000,0,MidpointRounding.AwayFromZero);
                long amount=checked(subtotal-reduction+(long)decimal.Round((subtotal-reduction)*(decimal)tax/10000,0,MidpointRounding.AwayFromZero));
                var payment=new PaymentWindow(amount) { Owner=this };
                if(payment.ShowDialog()!=true) return;
                var items=cart.Select(x=>new SaleItem { ProductId=x.Product.Id,Quantity=x.Quantity,ExpectedPriceMinor=x.Product.PriceMinor }).ToList();
                var result=sales.CheckoutSplit(userId,items,payment.CashTender,payment.Mpesa,payment.Reference,payment.Mpesa>0,discount,tax);
                cart.Clear(); RefreshCart();
                ReceiptPrinter.Show(this,result,"",payment.Reference);
            }
            catch(Exception ex) { MessageBox.Show(this,"Checkout failed: "+ex.Message,"Checkout"); }
        }
        private void RefreshCart()
        {
            total.Text="Total: "+Money(cart.Sum(x=>checked(x.Product.PriceMinor*x.Quantity)));
            status.Text="Open a shift before checkout. Whole-unit quantities only.";
        }
    }
}
