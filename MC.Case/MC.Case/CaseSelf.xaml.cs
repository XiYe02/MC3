using MC.Case.Lib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using MC.Case.Lib.Common;

namespace MC.Case
{
    /// <summary>
    /// CaseSelf.xaml 的交互逻辑
    /// </summary>
    public partial class CaseSelf : Window, INotifyPropertyChanged
    {
        private MC3ELib mC3ELib;//自己封装通信库

        public CaseSelf()
        {
            InitializeComponent();

            DataContext = this;//设置上下文

            #region 读M50
            Task.Run(async () =>
            {
                while (true)
                {
                    Dispatcher.Invoke(() =>
                    {
                        ReadM50();
                        ReadD50();
                    });

                    await Task.Delay(1000);
                }
            });
            #endregion
        }

        #region 属性改变通知
        public event PropertyChangedEventHandler? PropertyChanged;
        private void PropChangedNotify(string propName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }
        #endregion

        #region M50属性
        private bool _IsM50;

        public bool IsM50
        {
            get { return _IsM50; }
            set
            {
                _IsM50 = value;
                PropChangedNotify("IsM50");
            }
        }

        #endregion

        /// <summary>
        /// 连接
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnConn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                mC3ELib = new MC3ELib();
                mC3ELib.Open(txtIP.Text, int.Parse(txtPort.Text), 3000);

                btnConn.Visibility = Visibility.Collapsed;//隐藏连接按钮
                btnDisConn.Visibility = Visibility.Visible;//显示断开按钮
            }
            catch (Exception)
            {
                MessageBox.Show("连接失败");
            }
        }

        /// <summary>
        /// 断开
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnDisConn_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                mC3ELib.Close();

                btnConn.Visibility = Visibility.Visible;//显示连接按钮
                btnDisConn.Visibility = Visibility.Collapsed;//隐藏断开按钮
            }
        }

        #region M50操作
        /// <summary>
        /// 读M50
        /// </summary>
        private void ReadM50()
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                byte[] bytes = mC3ELib.BatchRead(Areas.M, 50, 1, OperateType.BIT);
                IsM50 = (bytes[0] == 0x10);
            }
        }

        /// <summary>
        /// 写M50
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                mC3ELib.BatchWriteBit(Areas.M, 50, [IsM50]);
            }
        }
        #endregion

        #region D50操作
        /// <summary>
        /// 读D50
        /// </summary>
        private void ReadD50()
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
             short[] shorts=   mC3ELib.BatchReadShort(Areas.D,50,1);
                txtD50.Text = shorts[0].ToString();
            }
        }

        /// <summary>
        /// 写D50
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void txtD50_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtD50.Text != "")
            {
                if (mC3ELib != null && mC3ELib.IsConnected)
                {
                    mC3ELib.BatchWriteWord(Areas.D, 50, [short.Parse(txtD50.Text)]);
                }
            }
        }
        #endregion
    }
}
