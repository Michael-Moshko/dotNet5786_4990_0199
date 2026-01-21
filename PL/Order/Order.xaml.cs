using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace PL.Order
{
    /// <summary>
    /// Legacy/placeholder WPF window.
    ///
    /// Notes:
    /// - This window currently contains no UI and no business logic.
    /// - The active order UI is implemented in `OrderListWindow` and `OrderWindow`.
    /// - Kept for compatibility unless you decide to remove it from the project.
    /// </summary>
    public partial class Order : Window
    {
        public Order()
        {
            InitializeComponent();
        }
    }
}
