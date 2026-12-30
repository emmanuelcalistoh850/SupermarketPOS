using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;
namespace SupermarketPOS
{
    internal sealed class ExpenseWindow : Window
    {
        internal ExpenseWindow(PosDatabase db,long user)
        {
            Title="Expenses"; Width=560; Height=520;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var panel=new StackPanel { Margin=new Thickness(20) }; Content=panel;
            panel.Children.Add(new TextBlock { Text="Expense ledger",FontSize=22,FontWeight=FontWeights.Bold });
            Func<string,TextBox> field=label=>{panel.Children.Add(new TextBlock {Text=label,Margin=new Thickness(0,8,0,2)});var t=new TextBox();panel.Children.Add(t);return t;};
            var category=field("Category"); var description=field("Description"); var amount=field("Amount (KES)");
            var save=new Button {Content="Record expense",Margin=new Thickness(0,12,0,8)};panel.Children.Add(save);
            var list=new ListBox {Height=160};panel.Children.Add(list);
            Action refresh=()=>{
                list.Items.Clear();
                using(var c=db.Open()) using(var cmd=c.CreateCommand()){
                    cmd.CommandText="SELECT created_utc,category,description,amount_minor FROM expenses ORDER BY id DESC LIMIT 100;";
                    using(var r=cmd.ExecuteReader()) while(r.Read()) list.Items.Add(r.GetString(0)+" | "+r.GetString(1)+" | "+r.GetString(2)+" | KES "+(r.GetInt64(3)/100m).ToString("0.00"));
                }
            };
            refresh();
            save.Click+=(s,e)=>{
                try {
                    decimal a;
                    if(string.IsNullOrWhiteSpace(category.Text)||string.IsNullOrWhiteSpace(description.Text)||!decimal.TryParse(amount.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out a)||a<=0||decimal.Round(a,2)!=a) throw new ArgumentException("Enter category, description and positive amount.");
                    long minor=checked((long)(a*100));
                    using(var c=db.Open()) using(var tx=c.BeginTransaction()) using(var cmd=c.CreateCommand()){
                        cmd.Transaction=tx;cmd.CommandText="SELECT count(*) FROM users WHERE id=$u AND active=1 AND role='admin';";cmd.Parameters.AddWithValue("$u",user);
                        if(Convert.ToInt32(cmd.ExecuteScalar())!=1) throw new InvalidOperationException("Administrator required.");
                        cmd.Parameters.AddWithValue("$c",category.Text.Trim());cmd.Parameters.AddWithValue("$d",description.Text.Trim());cmd.Parameters.AddWithValue("$a",minor);cmd.Parameters.AddWithValue("$t",DateTime.UtcNow.ToString("o"));
                        cmd.CommandText="INSERT INTO expenses(category,description,amount_minor,user_id,created_utc) VALUES($c,$d,$a,$u,$t);";cmd.ExecuteNonQuery();
                        cmd.CommandText="INSERT INTO audit_log(user_id,action,entity,entity_id,created_utc,details) VALUES($u,'create','expense',last_insert_rowid(),$t,$d);";cmd.ExecuteNonQuery();tx.Commit();
                    }
                    description.Clear();amount.Clear();refresh();
                } catch(Exception ex){MessageBox.Show(this,ex.Message);}
            };
        }
    }
}
