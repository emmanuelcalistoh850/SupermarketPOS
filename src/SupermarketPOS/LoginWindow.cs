using System;
using System.Windows;
using System.Windows.Controls;
using SupermarketPOS.Persistence;

namespace SupermarketPOS
{
    internal sealed class LoginWindow : Window
    {
        private readonly AuthService auth;
        private readonly TextBox username=new TextBox();
        private readonly PasswordBox password=new PasswordBox(), confirm=new PasswordBox();
        private readonly bool setup;
        internal Operator Current { get; private set; }
        internal LoginWindow(PosDatabase db)
        {
            auth=new AuthService(db); setup=auth.NeedsSetup();
            Title=setup?"Create administrator":"Operator login"; Width=380; Height=setup?340:280;
            ResizeMode=ResizeMode.NoResize; WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var panel=new StackPanel { Margin=new Thickness(20) }; Content=panel;
            panel.Children.Add(new TextBlock { Text=Title, FontSize=22, FontWeight=FontWeights.Bold });
            Field(panel,"Username",username); Field(panel,"Password",password);
            if(setup) Field(panel,"Confirm password (minimum 8 characters)",confirm);
            var button=new Button { Content=setup?"Create administrator":"Sign in", Margin=new Thickness(0,14,0,0), Padding=new Thickness(8), IsDefault=true };
            panel.Children.Add(button); button.Click+=(s,e)=>Submit();
            Loaded+=(s,e)=>username.Focus();
        }
        private static void Field(Panel panel,string label,Control input)
        { panel.Children.Add(new TextBlock { Text=label, Margin=new Thickness(0,8,0,2) }); input.Padding=new Thickness(5); panel.Children.Add(input); }
        private void Submit()
        {
            try
            {
                if(setup)
                {
                    if(password.Password!=confirm.Password) throw new ArgumentException("Passwords do not match.");
                    auth.CreateFirstAdmin(username.Text,password.Password);
                }
                Current=auth.Login(username.Text,password.Password);
                if(Current==null) { MessageBox.Show(this,"Invalid credentials."); return; }
                DialogResult=true;
            }
            catch(Exception ex) { MessageBox.Show(this,ex.Message,"Login"); }
        }
    }
}
