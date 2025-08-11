using MC.Case.Lib.Common;
using MC.Case.Lib.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace MC.Case.Lib
{
    /// <summary>
    /// 通信库封装
    /// </summary>
    public class MC3ELib
    {
        private Socket socket;
        public bool IsConnected = false;//是否连接

        /// <summary>
        /// 打开
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        /// <param name="timeout">接收数据超时时长</param>
        public void Open(string ip, int port, int timeout = 1000)
        {
            socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
            socket.ReceiveTimeout = timeout;
            socket.Connect(ip, port);
            IsConnected = true;//连接成功
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Close()
        {
            if (socket != null && socket.Connected)
            {
                socket.Close();
                IsConnected = false;
            }
        }

        /// <summary>
        /// 成批读
        /// </summary>
        /// <param name="area">存储区</param>
        /// <param name="startAddr">起始地址</param>
        /// <param name="count">读几个</param>
        /// <param name="operateType">子命令</param>
        /// <returns>数据结果byte数组</returns>
        public byte[] BatchRead(Areas area, int startAddr, short count, OperateType operateType = OperateType.WORD)
        {
            //首地址字节数组
            byte[] startAddrBytes = BitConverter.GetBytes(startAddr);//小端

            //首地址字节数组
            byte[] countAddrBytes = BitConverter.GetBytes(count);//小端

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

                       (byte)operateType,//子命令  00 00 字操作，00 01 bit操作
                       0x00,

                    startAddrBytes[0], //首地址
                    startAddrBytes[1],
                    startAddrBytes[2],

                    (byte)area,//存储区域代码。

                    countAddrBytes[0],//读取长度
                   countAddrBytes[1]
                ];

            //1、发送接收数据
            byte[] receiveBytes = SendAndReceive(readBytes);//发送接收
            //2、验证错误
            CheckReceive(receiveBytes);
            //3、解析数据
            return receiveBytes.ToList().GetRange(2, receiveBytes.Length - 2).ToArray();
        }

        /// <summary>
        /// 成批读
        /// </summary>
        /// <param name="area"></param>
        /// <param name="startAddr"></param>
        /// <param name="count"></param>
        /// <returns>short数组</returns>
        public short[] BatchReadShort(Areas area, int startAddr, short count)
        {
            //首地址字节数组
            byte[] startAddrBytes = BitConverter.GetBytes(startAddr);//小端

            //首地址字节数组
            byte[] countAddrBytes = BitConverter.GetBytes(count);//小端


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

                    startAddrBytes[0], //首地址
                    startAddrBytes[1],
                    startAddrBytes[2],

                    (byte)area,//存储区域代码。

                    countAddrBytes[0],//读取长度
                   countAddrBytes[1]
                ];

            //1、发送接收数据
            byte[] receiveBytes = SendAndReceive(readBytes);//发送接收
            //2、验证错误
            CheckReceive(receiveBytes);
            //3、解析数据
            receiveBytes = receiveBytes.ToList().GetRange(2, receiveBytes.Length - 2).ToArray();

            short[] shorts = new short[count];

            for (int i = 0; i < count; i++)
            {
                shorts[i] = BitConverter.ToInt16([receiveBytes[i * 2], receiveBytes[i * 2 + 1]]);
            }

            return shorts;
        }

        /// <summary>
        /// 随机读
        /// </summary>
        /// <param name="wordParas">word的数组</param>
        /// <param name="dwordParas">双word的数组</param>
        public void RadomRead(ReadPara[] wordParas, ReadPara[] dwordParas)
        {
            //字节个数
            short bytesCount = (short)((wordParas.Length + dwordParas.Length) * 4 + 8);
            byte[] bytesCountBytes = BitConverter.GetBytes(bytesCount);


            List<byte> readBytes =
                  [
                          0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        bytesCountBytes[0],//数据长度，当前字节往后的字节长度
                        bytesCountBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x03, //主命令
                       0x04,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       (byte)wordParas.Length,//读word个数
                       (byte)dwordParas.Length,//读双word个数
                ];

            #region 拼接参数
            List<byte> paraBytes = new List<byte>(); //参数字节
            foreach (ReadPara wordPara in wordParas)
            {
                byte[] addrBytes = BitConverter.GetBytes(wordPara.Addr);
                paraBytes.Add(addrBytes[0]);//地址
                paraBytes.Add(addrBytes[1]);
                paraBytes.Add(addrBytes[2]);

                paraBytes.Add((byte)wordPara.Area);
            }

            foreach (ReadPara dwordPara in dwordParas)
            {
                byte[] addrBytes = BitConverter.GetBytes(dwordPara.Addr);
                paraBytes.Add(addrBytes[0]);//地址
                paraBytes.Add(addrBytes[1]);
                paraBytes.Add(addrBytes[2]);

                paraBytes.Add((byte)dwordPara.Area);
            }
            #endregion
            readBytes.AddRange(paraBytes);

            //1、发送接收数据
            byte[] receiveBytes = SendAndReceive(readBytes.ToArray());//发送接收
            //2、验证错误
            CheckReceive(receiveBytes);
            //3、数据解析
            receiveBytes = receiveBytes.ToList().GetRange(2, receiveBytes.Length - 2).ToArray();

            int startIndex = 0;
            foreach (ReadPara wordPara in wordParas)//word
            {
                wordPara.DataBytes = receiveBytes.ToList().GetRange(startIndex, 2).ToArray();

                startIndex += 2;
            }

            foreach (ReadPara dwordPara in dwordParas)//double word
            {
                dwordPara.DataBytes = receiveBytes.ToList().GetRange(startIndex, 4).ToArray();

                startIndex += 4;
            }
        }

        /// <summary>
        /// 多块读
        /// </summary>
        /// <param name="wordParas">word的数组</param>
        /// <param name="bitParas">bit的数组</param>
        public void MultiRead(ReadPara[] wordParas, ReadPara[] bitParas)
        {
            //字节个数
            short bytesCount = (short)((wordParas.Length + bitParas.Length) * 6 + 8);
            byte[] bytesCountBytes = BitConverter.GetBytes(bytesCount);

            List<byte> readBytes =
                  [
                          0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        bytesCountBytes[0],//数据长度，当前字节往后的字节长度
                        bytesCountBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x06, //主命令
                       0x04,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       (byte)wordParas.Length,//读word个数
                       (byte)bitParas.Length,//读bit个数
                ];

            #region 拼接参数
            List<byte> paraBytes = new List<byte>(); //参数字节
            foreach (ReadPara wordPara in wordParas)
            {
                byte[] addrBytes = BitConverter.GetBytes(wordPara.Addr);
                paraBytes.Add(addrBytes[0]);//地址
                paraBytes.Add(addrBytes[1]);
                paraBytes.Add(addrBytes[2]);

                paraBytes.Add((byte)wordPara.Area);

                //读取长度
                byte[] countBytes = BitConverter.GetBytes(wordPara.Count);
                paraBytes.AddRange(countBytes);
            }

            foreach (ReadPara bitPara in bitParas)
            {
                byte[] addrBytes = BitConverter.GetBytes(bitPara.Addr);
                paraBytes.Add(addrBytes[0]);//地址
                paraBytes.Add(addrBytes[1]);
                paraBytes.Add(addrBytes[2]);

                paraBytes.Add((byte)bitPara.Area);


                //读取长度
                byte[] countBytes = BitConverter.GetBytes(bitPara.Count);
                paraBytes.AddRange(countBytes);
            }
            #endregion
            readBytes.AddRange(paraBytes);

            //1、发送接收数据
            byte[] receiveBytes = SendAndReceive(readBytes.ToArray());//发送接收
            //2、验证错误
            CheckReceive(receiveBytes);
            //3、解析数据
            int startIndex = 0;
            receiveBytes = receiveBytes.ToList().GetRange(2, receiveBytes.Length - 2).ToArray();
            foreach (ReadPara wordPara in wordParas)//word
            {
                wordPara.DataBytes = receiveBytes.ToList().GetRange(startIndex, wordPara.Count * 2).ToArray();

                startIndex += wordPara.Count * 2;
            }

            foreach (ReadPara bitPara in bitParas)//bit
            {
                bitPara.DataBytes = receiveBytes.ToList().GetRange(startIndex, bitPara.Count * 2).ToArray();

                startIndex += bitPara.Count * 2;
            }
        }

        /// <summary>
        /// 成批写
        /// </summary>
        /// <param name="area"></param>
        /// <param name="startAddr"></param>
        /// <param name="count"></param>
        /// <param name="valueBytes">要写进去值的byte数组</param>
        /// <param name="operateType"></param>
        public void BatchWrite(Areas area, int startAddr, short count, byte[] valueBytes, OperateType operateType = OperateType.WORD)
        {
            #region 数据验证
            if (operateType == OperateType.WORD)
            {
                if (valueBytes.Length != count * 2)
                {
                    throw new Exception("数据错误");
                }
            }

            if (operateType == OperateType.BIT)
            {
                if ((count / 2 + count % 2) != valueBytes.Length)
                {
                    throw new Exception("数据错误");
                }
            }
            #endregion

            short byteLen = (short)(12 + valueBytes.Length);//字节长度
            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);

            //首地址
            byte[] startAddrBytes = BitConverter.GetBytes(startAddr);

            //写入个数
            byte[] countBytes = BitConverter.GetBytes(count);

            List<byte> writeBytes =
                 [
                         0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x01, //主命令
                       0x14,

                       (byte)operateType,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                       startAddrBytes[0],
                       startAddrBytes[1],
                       startAddrBytes[2],

                      (byte) area,

                       countBytes[0],//写入个数
                       countBytes[1],
                ];

            writeBytes.AddRange(valueBytes);//数据

            //1、发送
            byte[] receiveBytes = SendAndReceive(writeBytes.ToArray());
            //2、验证结果
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 成批写word（方便调用人员调用）
        /// </summary>
        /// <param name="area"></param>
        /// <param name="startAddr"></param>
        /// <param name="values">要写进去的short数组</param>
        public void BatchWriteWord(Areas area, int startAddr, short[] values)
        {
            List<byte> valueBytes = new List<byte>();
            foreach (short s in values)
            {
                byte[] curBytes = BitConverter.GetBytes(s);
                valueBytes.AddRange(curBytes);
            }

            short byteLen = (short)(12 + values.Length * 2);//字节长度
            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);

            //首地址
            byte[] startAddrBytes = BitConverter.GetBytes(startAddr);

            //写入个数
            byte[] countBytes = BitConverter.GetBytes((short)values.Length);

            List<byte> writeBytes =
                 [
                         0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x01, //主命令
                       0x14,

                       0x00,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                       startAddrBytes[0],
                       startAddrBytes[1],
                       startAddrBytes[2],

                      (byte) area,

                       countBytes[0],//写入个数
                       countBytes[1],
                ];

            writeBytes.AddRange(valueBytes);//数据

            //1、发送
            byte[] receiveBytes = SendAndReceive(writeBytes.ToArray());
            //2、验证结果
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 成批写bit（方便调用人员调用）
        /// </summary>
        /// <param name="area"></param>
        /// <param name="startAddr"></param>
        /// <param name="values"></param>
        public void BatchWriteBit(Areas area, int startAddr, bool[] values)
        {
            short bytesLen = (short)(values.Length / 2 + values.Length % 2);

            byte[] valueBytes = new byte[bytesLen];
            for (int i = 0; i < bytesLen; i++)
            {
                //i*2 true\false
                //i*2+1 true\false\越界
                if (values[i * 2])//第一个是true
                {
                    if (i * 2 + 1 < values.Length)//没有越界
                    {
                        if (values[i * 2 + 1])
                        {
                            valueBytes[i] = 0x11;
                        }
                        else
                        {
                            valueBytes[i] = 0x10;
                        }
                    }
                    else
                    {
                        valueBytes[i] = 0x10;
                    }
                }
                else//第一个是false
                {
                    if (i * 2 + 1 < values.Length)//没有越界
                    {
                        if (values[i * 2 + 1])
                        {
                            valueBytes[i] = 0x01;
                        }
                        else
                        {
                            valueBytes[i] = 0x00;
                        }
                    }
                    else
                    {
                        valueBytes[i] = 0x00;
                    }
                }
            }

            short byteLen = (short)(12 + bytesLen);//字节长度
            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);

            //首地址
            byte[] startAddrBytes = BitConverter.GetBytes(startAddr);

            //写入个数
            byte[] countBytes = BitConverter.GetBytes((short)values.Length);

            List<byte> writeBytes =
                 [
                         0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x01, //主命令
                       0x14,

                       0x01,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                       startAddrBytes[0],
                       startAddrBytes[1],
                       startAddrBytes[2],

                      (byte) area,

                       countBytes[0],//写入个数
                       countBytes[1],
                ];

            writeBytes.AddRange(valueBytes);//数据

            //1、发送
            byte[] receiveBytes = SendAndReceive(writeBytes.ToArray());
            //2、验证结果
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 随机写bit
        /// </summary>
        /// <param name="writeParas"></param>
        public void RadomWriteBit(RadomWriteBitPara[] writeParas)
        {
            //字节长度
            short byteLen = (short)(7 + writeParas.Length * 5);
            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);

            List<byte> writeBytes =
                 [
                         0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x02, //主命令
                       0x14,

                       0x01,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                      (byte)writeParas.Length,//写几个位/位点数
                ];

            #region 组装所有项的报文
            List<byte> dataBytes = new List<byte>();
            foreach (RadomWriteBitPara writePara in writeParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(writePara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                dataBytes.Add((byte)writePara.Area);

                //值
                if (writePara.WriteBool)
                {
                    dataBytes.Add(0x01);
                }
                else
                {
                    dataBytes.Add(0x00);
                }
            }
            #endregion

            writeBytes.AddRange(dataBytes);

            //1、发送并接收
            byte[] receiveBytes = SendAndReceive(writeBytes.ToArray());
            //2、验证
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 随机写word
        /// </summary>
        /// <param name="writeWordParas">word的参数数据</param>
        /// <param name="writeDWordParas">双word的参数数据</param>
        public void RadomWriteWord(RadomWriteWordPara[] writeWordParas, RadomWriteWordPara[] writeDWordParas)
        {
            #region 数据验证 word必须2个字节，双word必须是4个字节
            foreach (RadomWriteWordPara wordPara in writeWordParas)
            {
                if (wordPara.WriteBytes.Length != 2)
                {
                    throw new Exception("word是2个字节");
                }
            }

            foreach (RadomWriteWordPara dWordPara in writeDWordParas)
            {
                if (dWordPara.WriteBytes.Length != 4)
                {
                    throw new Exception("双word是4个字节");
                }
            }
            #endregion
            //字节长度
            short byteLen = (short)(8 + writeWordParas.Length * 6 + writeDWordParas.Length * 8);
            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);

            List<byte> writeBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x02, //主命令
                       0x14,

                       0x00,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                      (byte)writeWordParas.Length,//写几个字
                      (byte)writeDWordParas.Length,//写几个双字
                ];

            #region 组装数据报文
            List<byte> dataBytes = new List<byte>();
            foreach (RadomWriteWordPara wordPara in writeWordParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(wordPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)wordPara.Area);

                //数据
                dataBytes.AddRange(wordPara.WriteBytes);
            }

            foreach (RadomWriteWordPara dWordPara in writeDWordParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(dWordPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)dWordPara.Area);

                //数据
                dataBytes.AddRange(dWordPara.WriteBytes);
            }
            #endregion

            writeBytes.AddRange(dataBytes);

            //发送并接收
            byte[] reveiceBytes = SendAndReceive(writeBytes.ToArray());
            //验证
            CheckReceive(reveiceBytes);
        }

        /// <summary>
        /// 随机写word（调用者直接传数字）
        /// </summary>
        /// <param name="writeWordParas"></param>
        /// <param name="writeDWordParas"></param>
        /// <exception cref="Exception"></exception>
        public void RadomWriteNum(RadomWriteWordPara[] writeWordParas, RadomWriteWordPara[] writeDWordParas)
        {
            //字节长度
            short byteLen = (short)(8 + writeWordParas.Length * 6 + writeDWordParas.Length * 8);
            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);

            List<byte> writeBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x02, //主命令
                       0x14,

                       0x00,//子命令  00 00 字操作  00 01 bit操作
                       0x00,

                      (byte)writeWordParas.Length,//写几个字
                      (byte)writeDWordParas.Length,//写几个双字
                ];

            #region 组装数据报文
            List<byte> dataBytes = new List<byte>();
            foreach (RadomWriteWordPara wordPara in writeWordParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(wordPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)wordPara.Area);

                //数据
                byte[] numBytes = BitConverter.GetBytes(wordPara.WriteShort);
                dataBytes.AddRange(numBytes);
            }

            foreach (RadomWriteWordPara dWordPara in writeDWordParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(dWordPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)dWordPara.Area);

                //数据
                byte[] numBytes = BitConverter.GetBytes(dWordPara.WriteInt);
                dataBytes.AddRange(numBytes);
            }
            #endregion

            writeBytes.AddRange(dataBytes);

            //发送并接收
            byte[] reveiceBytes = SendAndReceive(writeBytes.ToArray());
            //验证
            CheckReceive(reveiceBytes);
        }

        /// <summary>
        /// 多块写(直接写byte)
        /// </summary>
        /// <param name="wordParas">按word写</param>
        /// <param name="bitParas">按bit写</param>
        public void MultiWriteBytes(MutiWritePara[] wordParas, MutiWritePara[] bitParas)
        {
            #region 每一项自己个数都必须是偶数
            foreach (MutiWritePara wordPara in wordParas)
            {
                if (wordPara.WriteBytes.Length % 2 == 1)
                {
                    throw new Exception("word数据错误");
                }
            }

            foreach (MutiWritePara bitPara in bitParas)
            {
                if (bitPara.WriteBytes.Length % 2 == 1)
                {
                    throw new Exception("bit数据错误");
                }
            }
            #endregion

            #region 计算长度
            short byteLen = 8;
            foreach (MutiWritePara wordPara in wordParas)
            {
                byteLen += (short)(wordPara.WriteBytes.Length + 6);
            }

            foreach (MutiWritePara bitPara in bitParas)
            {
                byteLen += (short)(bitPara.WriteBytes.Length + 6);
            }

            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);
            #endregion

            List<byte> writeBytes =
                  [
                          0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x06, //主命令
                       0x14,

                       0x00,//子命令  00 00 字操作
                       0x00,


                       (byte)wordParas.Length,//word 操作个数
                       (byte)bitParas.Length,//bit 操作个数

                        //数据报文
                ];

            #region 组装数据报文
            List<byte> dataBytes = new List<byte>();
            foreach (MutiWritePara wordPara in wordParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(wordPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)wordPara.Area);

                //个数
                short count = (short)(wordPara.WriteBytes.Length / 2);
                byte[] countBytes = BitConverter.GetBytes(count);
                dataBytes.AddRange(countBytes);

                //值
                dataBytes.AddRange(wordPara.WriteBytes);
            }

            foreach (MutiWritePara bitPara in bitParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(bitPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)bitPara.Area);

                //个数
                short count = (short)(bitPara.WriteBytes.Length / 2);
                byte[] countBytes = BitConverter.GetBytes(count);
                dataBytes.AddRange(countBytes);

                //值
                dataBytes.AddRange(bitPara.WriteBytes);
            }

            writeBytes.AddRange(dataBytes);
            #endregion

            //发送并接收
            byte[] receiveBytes = SendAndReceive(writeBytes.ToArray());

            //验证
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 多块写(直接写short)
        /// </summary>
        /// <param name="wordParas">按word写</param>
        /// <param name="bitParas">按bit写</param>
        public void MultiWriteShorts(MutiWritePara[] wordParas, MutiWritePara[] bitParas)
        {
            #region 计算长度
            short byteLen = 8;
            foreach (MutiWritePara wordPara in wordParas)
            {
                byteLen += (short)(wordPara.WriteShort.Length * 2 + 6);
            }

            foreach (MutiWritePara bitPara in bitParas)
            {
                byteLen += (short)(bitPara.WriteShort.Length * 2 + 6);
            }

            byte[] byteLenBytes = BitConverter.GetBytes(byteLen);
            #endregion

            List<byte> writeBytes =
                  [
                          0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        byteLenBytes[0],//数据长度，当前字节往后的字节长度  需要调整？？？？？？？？
                        byteLenBytes[1],

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x06, //主命令
                       0x14,

                       0x00,//子命令  00 00 字操作
                       0x00,


                       (byte)wordParas.Length,//word 操作个数
                       (byte)bitParas.Length,//bit 操作个数

                        //数据报文
                ];

            #region 组装数据报文
            List<byte> dataBytes = new List<byte>();
            foreach (MutiWritePara wordPara in wordParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(wordPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)wordPara.Area);

                //个数
                short count = (short)(wordPara.WriteShort.Length);
                byte[] countBytes = BitConverter.GetBytes(count);
                dataBytes.AddRange(countBytes);

                //值
                List<byte> shortBytes = new List<byte>();
                foreach (short s in wordPara.WriteShort)
                {
                    byte[] sBytes = BitConverter.GetBytes(s);
                    dataBytes.AddRange(sBytes);
                }
            }

            foreach (MutiWritePara bitPara in bitParas)
            {
                //首地址
                byte[] addrBytes = BitConverter.GetBytes(bitPara.Addr);
                dataBytes.Add(addrBytes[0]);
                dataBytes.Add(addrBytes[1]);
                dataBytes.Add(addrBytes[2]);

                //存储区
                dataBytes.Add((byte)bitPara.Area);

                //个数
                short count = (short)(bitPara.WriteShort.Length);
                byte[] countBytes = BitConverter.GetBytes(count);
                dataBytes.AddRange(countBytes);

                //值
                List<byte> shortBytes = new List<byte>();
                foreach (short s in bitPara.WriteShort)
                {
                    byte[] sBytes = BitConverter.GetBytes(s);
                    dataBytes.AddRange(sBytes);
                }
            }

            writeBytes.AddRange(dataBytes);
            #endregion

            //发送并接收
            byte[] receiveBytes = SendAndReceive(writeBytes.ToArray());

            //验证
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 启动PLC
        /// </summary>
        /// <param name="executeType">操作模式</param>
        /// <param name="cleanMode">清空模式</param>
        public void Run(ExecuteType executeType = ExecuteType.Normal, CleanMode cleanMode = CleanMode.Normal)
        {
            byte[] runBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x0A,//数据长度，当前字节往后的字节长度
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x01, //主命令
                       0x10,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       (byte)executeType,//操作模式 00 00 不强制执行；00 03 强制执行
                       0x00,

                       (byte)cleanMode,//清空模式 00 不清空；01 清空锁存以外 02 全部清空

                       0x00//固定
                ];

            //发送并接收
            byte[] receiveBytes = SendAndReceive(runBytes);
            //验证
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 停止
        /// </summary>
        /// <param name="executeType">操作模式</param>
        public void Stop(ExecuteType executeType = ExecuteType.Normal)
        {
            byte[] stopBytes =
                [
                        0x50,//请求副头部，固定50 00
                        0x00,

                        0x00,//网络号

                        0xFF,//PLC编号，固定值

                        0xFF,//目标模块IO编号，固定FF 03
                        0x03,

                        0x00,//目标模块站号

                        0x08,//数据长度，当前字节往后的字节长度
                        0x00,

                        0x10,//PLC响应超时时间，以250ms为单位计算  16*250ms
                        0x00,

                       0x02, //主命令
                       0x10,

                       0x00,//子命令  00 00 字操作
                       0x00,

                       (byte)executeType,//操作模式 00 01 不强制执行；00 03 强制执行
                       0x00,
                ];

            //发送并接收
            byte[] receiveBytes = SendAndReceive(stopBytes);
            //验证
            CheckReceive(receiveBytes);
        }

        /// <summary>
        /// 发送并接收返回的数据
        /// </summary>
        /// <param name="sendBytes">发送的数据</param>
        /// <returns>数据数据(包括错误代码)</returns>
        private byte[] SendAndReceive(byte[] sendBytes)
        {
            socket.Send(sendBytes);//发送

            byte[] reveiveBytes = new byte[9];

            socket.Receive(reveiveBytes);//接收

            short dataLen = BitConverter.ToInt16([reveiveBytes[7], reveiveBytes[8]]);

            reveiveBytes = new byte[dataLen];//数据长度
            socket.Receive(reveiveBytes);//再次接收
            return reveiveBytes;
        }

        /// <summary>
        /// 验证接收的数据
        /// </summary>
        /// <param name="receiveBytes">要验证的数据(包含错误代码)</param>
        private void CheckReceive(byte[] receiveBytes)
        {
            string checkCode = receiveBytes[0].ToString("X2") + receiveBytes[1].ToString("X2");
            if (checkCode != "0000")
            {
                if (ErrorDictionary.ErrorCodes.ContainsKey(checkCode))//防止字典里的错误码没写全
                {
                    throw new Exception(ErrorDictionary.ErrorCodes[checkCode]);
                }
                else
                {
                    throw new Exception("未知错误");
                }
            }
        }
    }
}
