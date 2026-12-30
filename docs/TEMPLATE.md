# RovaPOS template adaptation

Source: https://github.com/mohamedelareeg/WPF-POS (MIT; see licenses/RovaPOS-LICENSE.txt).

The current shell adapts the blue gradient navigation/header visual direction of RovaPOS MainWindow.xaml and Main.xaml to our left-to-right WPF application. Navigation currently opens placeholders only.

This is a selective visual adaptation, not a full import. The upstream application uses image assets, code-behind, external dependencies and a sample database. Its business logic and assets have not been imported. Review third-party asset rights and compatibility before importing more. Our own SQLite foundation remains separate.

Next: adapt the cashier screen layout and relevant product/inventory views from the template, replacing their data bindings with our own application services. Do not treat placeholder screens as operational.
