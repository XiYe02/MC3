using HslCommunication;
using HslCommunication.Profinet.Melsec;
using MC.Case.Lib;
using MC.Case.Lib.Common;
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

namespace MC.Case
{
    /// <summary>
    /// CaseThird.xaml 的交互逻辑
    /// </summary>
    public partial class CaseThird : Window,INotifyPropertyChanged
    {
        private MC3ELib mC3ELib;//自己封装通信库

        private MelsecMcNet melsec;
        private bool IsConnected = false;//是否连接
        //mcprotocol hslcommunication

        public CaseThird()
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
                melsec = new MelsecMcNet(txtIP.Text, int.Parse(txtPort.Text));
                melsec.ConnectTimeOut = 100;
                OperateResult connRst = melsec.ConnectServer();
                if (connRst.IsSuccess)
                {
                    IsConnected = true;//已经连接
                    btnConn.Visibility = Visibility.Collapsed;//隐藏连接按钮
                    btnDisConn.Visibility = Visibility.Visible;//显示断开按钮
                }
                else
                {
                    MessageBox.Show("连接失败");
                }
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
            if (melsec != null && IsConnected)
            {
                melsec.ConnectClose();

                IsConnected = false;//断开连接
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
            if (melsec != null && IsConnected)
            {
                IsM50= melsec.ReadBool("M50").Content;
            }
        }

        /// <summary>
        /// 写M50
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void CheckBox_Click(object sender, RoutedEventArgs e)
        {
            if (melsec != null && IsConnected)
            {
                melsec.Write("M50", IsM50);
            }
        }
        #endregion

        #region D50操作
        /// <summary>
        /// 读D50
        /// </summary>
        private void ReadD50()
        {
            if (melsec != null && IsConnected)
            {
                txtD50.Text= melsec.ReadInt16("D50").Content.ToString();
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
                if (melsec != null && IsConnected)
                {
                    melsec.Write("D50", short.Parse(txtD50.Text));
                }
            }
        }
        #endregion
    }
}
