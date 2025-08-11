using MC.Case.Lib;
using MC.Case.Lib.Common;
using MC.Case.Lib.Models;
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

namespace MC.Case
{
    /// <summary>
    /// TestLib.xaml 的交互逻辑
    /// </summary>
    public partial class TestLib : Window
    {
        public TestLib()
        {
            InitializeComponent();
        }

        MC3ELib mC3ELib = new MC3ELib();

        /// <summary>
        /// 连接
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnTestConn_Click(object sender, RoutedEventArgs e)
        {
            mC3ELib.Open("192.168.159.1", 5000,3000);
        }

        private void btnTestClose_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                mC3ELib.Close();
            }
        }

        /// <summary>
        /// 成批读
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnBatchRead_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                //   //从D1开始读2个word
                //   short count = 2; 
                //byte[] bytes=   mC3ELib.BatchRead(Areas.D,1, count, OperateType.WORD);

                //   short[] shorts= new short[count];

                //   for (int i = 0; i < count; i++)
                //   {
                //       shorts[i] = BitConverter.ToInt16([bytes[i*2], bytes[i * 2+1]]);
                //   }

                ////从x0开始读2个bit
                //short count = 3;
                //byte[] bytes = mC3ELib.BatchRead(Areas.X, 1, count, OperateType.BIT);

                //bool[] bools = new bool[count];

                ////00 01 10 11
                //for (int i = 0; i < bytes.Length; i++)
                //{ 
                //    byte curByte=bytes[i];
                //    if (curByte == 0x00)
                //    {
                //        if (i * 2 < count)
                //        {
                //            bools[i * 2] = false;
                //        }
                //        if (i * 2 + 1 < count)
                //        {
                //            bools[i * 2 + 1] = false;
                //        }
                //    }
                //    if (curByte == 0x01)
                //    {
                //        if (i * 2 < count)
                //        {
                //            bools[i * 2] = false;
                //        }
                //        if (i * 2 + 1 < count)
                //        {
                //            bools[i * 2 + 1] = true;
                //        }
                //    }
                //    if (curByte == 0x10)
                //    {
                //        if (i * 2 < count)
                //        {
                //            bools[i * 2] = true;
                //        }
                //        if (i * 2 + 1 < count)
                //        {
                //            bools[i * 2 + 1] = false;
                //        }
                //    }
                //    if (curByte == 0x11)
                //    {
                //        if (i * 2 < count)
                //        {
                //            bools[i * 2] = true;
                //        }
                //        if (i * 2 + 1 < count)
                //        {
                //            bools[i * 2 + 1] = true;
                //        }
                //    }
                //}

                //   //从D1开始读2个word
                short[] shorts = mC3ELib.BatchReadShort(Areas.D, 1, 2);
            }
        }

        /// <summary>
        /// 随机读
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRadomRead_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                //word
                ReadPara[] wordParas = [
                     new ReadPara{  Area= Areas.D, Addr=5},
                     new ReadPara{  Area= Areas.X, Addr=0},
                    ];


                ReadPara[] dwordParas = [
                    new ReadPara{  Area= Areas.D, Addr=8},
                    ];
                mC3ELib.RadomRead(wordParas, dwordParas);

                //short s=    BitConverter.ToInt16(wordParas[0].DataBytes);

                //    short s1 = BitConverter.ToInt16([dwordParas[0].DataBytes[0], dwordParas[0].DataBytes[1]]);
                //    short s2 = BitConverter.ToInt16([dwordParas[0].DataBytes[2], dwordParas[0].DataBytes[3]]);

                byte[] bytes = wordParas[1].DataBytes;
                bool[] bools = new bool[bytes.Length * 8];

                //[0x03, 0x01]
                //[0000 0011,0000 0001]
                for (int i = 0; i < bytes.Length; i++)
                {
                    byte curByte = bytes[i];
                    for (int j = 0; j < 8; j++)
                    {
                        bools[i * 8 + j] = (curByte & (1 << j)) != 0;//检查第j位是否为1
                    }
                }
            }
        }

        /// <summary>
        /// 多块读
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnMultiRead_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                ReadPara[] wordParas = [
                    new ReadPara{  Area= Areas.D, Addr=5,Count=2},
                     new ReadPara{  Area= Areas.X, Addr=0,Count=1},
                    ];


                ReadPara[] bitParas = [
                    new ReadPara{  Area= Areas.M, Addr=0,Count=2},
                    ];

                mC3ELib.MultiRead(wordParas, bitParas);
            }
        }

        /// <summary>
        /// 成批写
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnBatchWrite_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                short s1 = 123;
                short s2 = 456;

                byte[] s1Bytes = BitConverter.GetBytes(s1);
                byte[] s2Bytes = BitConverter.GetBytes(s2);


                //mC3ELib.BatchWrite(Areas.D, 5, 2, [s1Bytes[0], s1Bytes[1], s2Bytes[0]] , OperateType.WORD);

                //mC3ELib.BatchWriteWord(Areas.D, 5, [888,999]);

                // mC3ELib.BatchWrite(Areas.X, 0, 3, [0x10,0x10], OperateType.BIT);
                mC3ELib.BatchWriteBit(Areas.X, 0, [true, true, false, true]);
            }
        }

        /// <summary>
        /// 随机写bit
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRadomWriteBit_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                RadomWriteBitPara radomWriteBitPara1 = new RadomWriteBitPara { Area = Areas.X, Addr = 0, WriteBool = true };
                RadomWriteBitPara radomWriteBitPara2 = new RadomWriteBitPara { Area = Areas.M, Addr = 1, WriteBool = true };
                RadomWriteBitPara radomWriteBitPara3 = new RadomWriteBitPara { Area = Areas.M, Addr = 2, WriteBool = false };

                mC3ELib.RadomWriteBit([radomWriteBitPara1, radomWriteBitPara2, radomWriteBitPara3]);
            }
        }

        /// <summary>
        /// 随机写word
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRadomWriteWord_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                ////D0(111) D1 分别写一个word
                //short d0 = 111;
                //byte[] d0Bytes = BitConverter.GetBytes(d0);

                //short d1 = 123;
                //byte[] d1Bytes = BitConverter.GetBytes(d1);

                ////D5写一个双word
                //int d5 = 888;
                //byte[] d5Bytes = BitConverter.GetBytes(d5);

                //RadomWriteWordPara writeWordPara1 =new RadomWriteWordPara {   Area= Areas.D, Addr=0, WriteBytes= d0Bytes };
                //RadomWriteWordPara writeWordPara2 = new RadomWriteWordPara { Area = Areas.D, Addr = 1, WriteBytes = d1Bytes };

                //RadomWriteWordPara writeWordPara3 = new RadomWriteWordPara { Area = Areas.D, Addr = 5, WriteBytes = d5Bytes };

                //mC3ELib.RadomWriteWord([writeWordPara1, writeWordPara2], [writeWordPara3]);


                //D0(111) D1 分别写一个word
                RadomWriteWordPara writeWordPara1 = new RadomWriteWordPara { Area = Areas.D, Addr = 0,  WriteShort=123 };
                RadomWriteWordPara writeWordPara2 = new RadomWriteWordPara { Area = Areas.D, Addr = 1, WriteShort=456 };

                //D5写一个双word
                RadomWriteWordPara writeWordPara3 = new RadomWriteWordPara { Area = Areas.D, Addr = 5, WriteInt=999 };

                mC3ELib.RadomWriteNum([writeWordPara1, writeWordPara2], [writeWordPara3]);
            }
        }

        /// <summary>
        /// 多块写
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnMultiWrite_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                //MutiWritePara[] wordParas = [
                //    //从D5开始写2个word
                //    new MutiWritePara{  Area= Areas.D, Addr=5, WriteBytes=[0x7A,0x00,0x7B,0x00]},//122,123

                // //   从X0开始写1个word
                // //0000 0000   0000 0111
                // // 0000 0000   0000 0111
                //     new MutiWritePara{  Area= Areas.X, Addr=0, WriteBytes=[0x07,0x00,0x07,0x00]},
                //    ];

                //MutiWritePara[] bitParas = [

                //    //从M0开始写1个word(bit)
                //    //0000 0000   0000 0111
                //     new MutiWritePara{  Area= Areas.M, Addr=0, WriteBytes=[0x07,0x00]},
                //    ];

                //mC3ELib.MultiWriteBytes(wordParas, bitParas);

                MutiWritePara[] wordParas = [
                    //从D5开始写2个word
                    new MutiWritePara{  Area= Areas.D, Addr=5, WriteShort=[111,222]},//122,123

                 //   从X0开始写1个word
                 //0000 0000   0000 0111
                 // 0000 0000   0000 0111
                     new MutiWritePara{  Area= Areas.X, Addr=0,  WriteShort=[8]},
                    ];

                MutiWritePara[] bitParas = [

                    //从M0开始写1个word(bit)
                    //0000 0000   0000 0100
                     new MutiWritePara{  Area= Areas.M, Addr=0, WriteShort=[8]},
                    ];

                mC3ELib.MultiWriteShorts(wordParas, bitParas);
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnRun_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                mC3ELib.Run();
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            if (mC3ELib != null && mC3ELib.IsConnected)
            {
                mC3ELib.Stop();
            }
        }
    }
}
