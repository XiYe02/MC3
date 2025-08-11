using MC.Case.Lib;
using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace MC.Case
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 成批读
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnBatchRead_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.124.11", 5000);

            //从D10开始读5个 
            //成批读
            byte[] readBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x0C,//数据长度，当前字节往后的字节长度
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,


                       0x01, //主命令
                       0x04,

                       0x00,//子命令  00 00 字操作，00 01 bit操作
                       0x00,


                    0x0A, //首地址
                    0x00,
                    0x00,

                    0xA8,//存储区域代码。

                    0x05,//读取长度
                    0x00
                ];

            //从X0开始读6个bit
            readBytes =
               [
                       0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x0C,//数据长度，当前字节往后的字节长度
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,


                       0x01, //主命令
                       0x04,

                       0x01,//子命令  00 00 字操作，00 01 bit操作
                       0x00,


                    0x00, //首地址
                    0x00,
                    0x00,

                    0x9C,//存储区域代码。

                    0x06,//读取长度
                    0x00
               ];
            socket.Send(readBytes);//发送
        }

        /// <summary>
        /// 随机读(多个存储区，每个存储区只能一个数据)
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRadomRead_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.124.13", 5000);

            //D5读一个word
            //X0读一个word
            //D8读一个双word=4个byte
            byte[] readBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x14,//数据长度，当前字节往后的字节长度
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x03, //主命令
                       0x04,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       0x02,//读2个word
                       0x01,//读1个双word
                  
                        //D5读一个word
                        0x05,
                        0x00,
                        0x00,
                        0xA8,//存储区

                        //X0读一个word
                        0x00,
                        0x00,
                        0x00,
                        0x9C,//存储区

                         //D8读一个双word=4个byte
                        0x08,
                        0x00,
                        0x00,
                        0xA8,//存储区
                ];

            socket.Send(readBytes);//发送
        }

        /// <summary>
        /// 多块读
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnMultiRead_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.124.13", 5000);

            //从D5开始读2个word
            //从X0开始读1个word
            //从M0开始读1个word(bit)
            byte[] readBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x1A,//数据长度，当前字节往后的字节长度
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x06, //主命令
                       0x04,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       0x02,//2项要求是word
                       0x01,//后一项要求bit
                  
                        //D5读一个word
                        0x05,
                        0x00,
                        0x00,
                        0xA8,//存储区
                        0x02,//2个word
                        0x00,

                         //从X0开始读1个word
                        0x00,
                        0x00,
                        0x00,
                        0x9C,//存储区
                        0x01,//1个word
                        0x00,

                         //从M0开始读1个word(bit)
                        0x00,
                        0x00,
                        0x00,
                        0x90,//存储区
                        0x01,//1个word
                        0x00
                ];

            socket.Send(readBytes);//发送
        }

        /// <summary>
        /// 成批写
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnBatchWrite_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.159.1", 5000);

            byte[] readBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x0E,//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x01, //主命令
                       0x14,

                       0x01,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                       //从x3开始写4个bit 都写true
                       0x03,
                       0x00,
                       0x00,

                       0x9C,

                       0x04,//写入个数
                       0x00,

                       //值
                      0x11,
                      0x11
                ];

            socket.Send(readBytes);//发送
        }

        /// <summary>
        /// 随机写(bit操作)
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRandomWrite_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.159.1", 5000);

            //X0 true，M1 true
            byte[] readBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x11,//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x02, //主命令
                       0x14,

                       0x01,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                      //X0 true，M1 true
                      0x02,//写几个位/位点数

                      //X0 true
                      0x00,
                      0x00,
                      0x00,
                      0x9C,
                      0x01,

                       //M1 true
                      0x01,
                      0x00,
                      0x00,
                      0x90,
                      0x01,
                ];

            socket.Send(readBytes);//发送
        }

        /// <summary>
        /// 随机写(word操作)
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRandomWriteWord_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.159.1", 5000);

            //D5 写一个word，122，
            //X0 写一个word 7

            //D10 写一个双word
            byte[] readBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x1C,//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x02, //主命令
                       0x14,

                       0x00,//子命令  00 00 字操作  00 01 bit操作
                       0x00,


                      0x02,//写word个数
                      0x01,//写双word个数

                     //D5 写一个word，123，
                    0x05,
                    0x00,
                    0x00,
                    0xA8,

                    0x7B,
                    0x00,

                    //X0 写一个word 7
                    0x00,
                    0x00,
                    0x00,
                    0x9C,

                    0x07,//0000 0111
                    0x00,//0000 0000

                    //D10 写一个双word 
                    0x0A,
                    0x00,
                    0x00,
                    0xA8,

                    0x7B,//D10 123
                    0x00,

                    0x7C,//D11 124
                    0x00,
                ];

            socket.Send(readBytes);//发送
        }

        /// <summary>
        /// 多块写
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnMultiWrite_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.159.1", 5000);

            //从D5开始写2个word，
            //从X0开始写1个word

            //从M0开始写1个word(bit)
            byte[] readBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x1C,//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x06, //主命令
                       0x14,

                       0x00,//子命令  00 00 字操作
                       0x00,

                         //从D5开始写2个word，
                        //从X0开始写1个word

                        //从M0开始写1个word(bit)
                       0x02,//word 操作个数
                       0x00,//bit 操作个数

                        //从D5开始写2个word，
                        0x05,
                        0x00,
                        0x00,

                        0xA8,

                        0x02,//个数
                        0x00,

                        //值
                        0x7A, //D5的值
                        0x00,

                        0x7B,//D6的值
                        0x00,

                         //从X0开始写2个word
                         0x00,
                        0x00,
                        0x00,

                        0x9C,

                        0x02,
                        0x00,

                        0x07,//0000 0111 x7-x0
                        0x00,//0000 0000 x17-x10

                         0x08,//0000 0111 x7-x0
                        0x00,//0000 0000 x17-x10

                        ////从M0开始写1个word(bit)
                        //0x00,
                        //0x00,
                        //0x00,

                        //0x90,

                        //0x02,
                        //0x00,

                        //0x08,//0000 0111 m7-x0
                        //0x00,//0000 0000 x15-x8

                        // 0x07,//0000 0111 m7-x0
                        //0x00,//0000 0000 x15-x8
                ];

            socket.Send(readBytes);//发送
        }

        /// <summary>
        /// 启动
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRun_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.159.1", 5000);

            byte[] runBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x0A,//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x01, //主命令
                       0x10,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       0x03,//操作模式 00 00 不强制执行；00 03 强制执行
                       0x00,

                       0x00,//清空模式 00 不清空；01 清空锁存以外 02 全部清空

                       0x00//固定
                ];

            socket.Send(runBytes);//发送
        }

        /// <summary>
        /// 停止
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.Connect("192.168.159.1", 5000);

            byte[] stopBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x08,//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x02, //主命令
                       0x10,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       0x03,//操作模式 00 01 不强制执行；00 03 强制执行
                       0x00,
                ];

            socket.Send(stopBytes);//发送
        }

       
    }
}