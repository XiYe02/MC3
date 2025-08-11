using AxActProgTypeLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MC.Server
{
    public partial class FrmServer : Form
    {
        AxActProgType axActProgType = new AxActProgType();
        public FrmServer()
        {
            InitializeComponent();

            axActProgType = new AxActProgType();

            axActProgType.BeginInit();
            Controls.Add(axActProgType);
            axActProgType.EndInit();
        }

        /// <summary>
        /// 启动/停止
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnControl_Click(object sender, EventArgs e)
        {
            if (btnControl.Text == "启动服务")
            {
                axActProgType.ActUnitType = 0x30;
                axActProgType.ActProtocolType = 0x00;
                int code = axActProgType.Open();
                if (code == 0)
                {
                    AppendMsg("连接成功");
                }
                else
                {
                    AppendMsg("连接失败");
                }


                Task task = Task.Run(async () =>
                {
                    while (!Start())
                    {
                        AppendMsg("服务启动失败，正在重试....");
                        await Task.Delay(1000);
                    }
                    AppendMsg($"服务器启动成功！IP:{txtIP.Text} Port: {txtPort.Text}");
                    isTcpConnected = true;
                });
                Task.WaitAll(new Task[] { task });

                if (isTcpConnected)
                {
                    btnControl.Text = "停止服务";
                }
            }
            else if (btnControl.Text == "停止服务")
            {
                int code = axActProgType.Close();
                if (code == 0)
                {
                    AppendMsg("已断开连接");
                }
                else
                {
                    AppendMsg("断开失败");
                }

                try
                {
                    Stop();

                    AppendMsg("服务已停止");

                    btnControl.Text = "启动服务";
                }
                catch (Exception ex)
                {
                    AppendMsg($"TCP服务停止失败！{ex.Message}");
                }
            }
        }

        /// <summary>
        /// 停止服务
        /// </summary>
        private void Stop()
        {
            if (socketServer?.Connected ?? false) socketServer.Shutdown(SocketShutdown.Both);
            {
                socketServer?.Close();
                socketServer = null;
            }
        }
        /// <summary>
        /// 清空消息文本框
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnClear_Click(object sender, EventArgs e)
        {
            rtbMsg.Text = "";
        }

        Socket socketServer = null;
        Socket clientSocket = null;
        bool isTcpConnected = false;
        /// <summary>
        /// 启动服务
        /// </summary>
        private bool Start()
        {
            try
            {
                //1 创建Socket对象
                socketServer = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                //2 绑定ip和端口 
                IPEndPoint ipEndPoint = new IPEndPoint(IPAddress.Parse(this.txtIP.Text), int.Parse(this.txtPort.Text));
                socketServer.Bind(ipEndPoint);
                socketServer.ReceiveTimeout = 600000;
                socketServer.SendTimeout = 600000;

                //3、开启侦听(等待客户机发出的连接),并设置最大客户端连接数为10
                socketServer.Listen(10);

                Task.Run(() => { Accept(socketServer); });

                return true;
            }
            catch (Exception ex)
            {
                AppendMsg($"TCP服务器启动异常:{ex.Message}");
            }
            return false;
        }

        /// <summary>
        /// 客户端连接到服务端
        /// </summary>
        /// <param name="socket"></param>
        private void Accept(Socket socket)
        {
            Task.Run(async () =>
           {
               while (true)
               {
                   try
                   {
                       //阻塞等待客户端连接
                       if (socket != null)
                       {
                           clientSocket = socket.Accept();
                           if (clientSocket != null)
                           {
                               AppendMsg($"{clientSocket.RemoteEndPoint.ToString()}已连接");
                               _ = Task.Run(() => { Receive(clientSocket); });
                           }
                       }
                   }
                   catch (SocketException ex)
                   {
                       isTcpConnected = false;

                       if (clientSocket?.Connected ?? false)
                           clientSocket.Shutdown(SocketShutdown.Both);
                       clientSocket?.Close();

                       if (ex.SocketErrorCode != SocketError.Interrupted)
                       {
                           AppendMsg(ex.Message);
                       }
                   }

                   await Task.Delay(1000);
               }
           });

        }

        /// <summary>
        /// 接收客户端发送的消息
        /// </summary>
        /// <param name="newSocket"></param>
        void Receive(Socket newSocket)
        {
            while (newSocket.Connected)
            {
                string pType = "Qna-3E";

                try
                {
                    List<byte> completeRequetData = new List<byte>();

                    // 接收
                    List<byte> respBytes = Qna3EReceive(newSocket);
                    // 处理
                    Qna3EProcess(respBytes);

                }
                catch (Exception ex)
                {
                    AppendMsg(ex.Message);
                    isTcpConnected = false;
                }
            }
        }

        /// <summary>
        /// 接收
        /// </summary>
        /// <param name="socket">socket</param>
        /// <returns></returns>
        private List<byte> Qna3EReceive(Socket socket)
        {
            List<byte> bytes = new List<byte>();
            byte[] respBytes = new byte[9];
            var len = socket.Receive(respBytes, 0, 9, SocketFlags.None);
            if (len == 0)
            {
                isTcpConnected = false;
                if (socket.Connected) socket.Shutdown(SocketShutdown.Both);
                socket.Close();
                throw new Exception("连接断开");
            }
            bytes.AddRange(respBytes);

            ushort dataLen = BitConverter.ToUInt16(new byte[] { respBytes[7], respBytes[8] }, 0);
            respBytes = new byte[dataLen];
            len = socket.Receive(respBytes, 0, dataLen, SocketFlags.None);
            if (len == 0)
            {
                isTcpConnected = false;
                if (socket.Connected) socket.Shutdown(SocketShutdown.Both);
                socket.Close();
                throw new Exception("连接断开");
            }
            bytes.AddRange(respBytes);

            return bytes;
        }

        private void Qna3EProcess(List<byte> reqBytes)
        {
            int radix = rb8.Checked ? 8 : 16;

            AppendMsg($"请求:{string.Join(" ", reqBytes.Select(b => b.ToString("X2")))}");
            // 成批读取
            if (reqBytes[11] == 0x01 && reqBytes[12] == 0x04)
            {
                // 软元件编号
                uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[15], reqBytes[16], reqBytes[17], 0x00 }, 0);
                // 软元件代码
                byte code = reqBytes[18];
                string area_str = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                // 读取点数
                ushort count = BitConverter.ToUInt16(new byte[] { reqBytes[19], reqBytes[20] }, 0);
                // 如果是按字请求位软元件，则按一个字16个地址算
                if (reqBytes[13] == 0x00 && new byte[] { 0x9C, 0x9D, 0x90 }.Contains(code))
                    count *= 16;

                short[] values = new short[count];

                string[] addrs = new string[count];
                for (int i = 0; i < count; i++)
                {
                    if (new byte[] { 0x9C, 0x9D }.Contains(code))
                    {
                        if (radix == 16)
                        {
                            addr = Convert.ToUInt32(reqBytes[17].ToString("X2") + reqBytes[16].ToString("X2") + reqBytes[15].ToString("X2"), 16);
                            addrs[i] = area_str + (addr + i).ToString("X");
                        }
                        else if (radix == 8)
                            addrs[i] = area_str + (((addr + i) % 8) + ((addr + i) / 8 * 10)).ToString();
                    }
                    else
                        addrs[i] = area_str + (addr + i).ToString();
                }
                AppendMsg($"请求地址:{string.Join(" ", addrs)}");
                int result = axActProgType.ReadDeviceRandom2(string.Join("\n", addrs), count, out values[0]);

                // 组装响应报文
                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;

                // 数据部分
                if (reqBytes[13] == 0x01)//按位
                {
                    int index = 0;
                    List<byte> datas = new List<byte>();
                    for (int i = 0; i < count; i++)
                    {
                        if (i % 2 == 0)
                        {
                            byte b = 0x00;
                            datas.Add(b);
                            datas[index] |= (byte)(values[i] << 4);
                        }
                        else
                        {
                            datas[index] |= (byte)values[i];
                            index++;
                        }
                    }
                    // 响应数据长度+状态
                    respBytes.Add((byte)((datas.Count + 2) % 256));
                    respBytes.Add((byte)((datas.Count + 2) / 256 % 256));
                    respBytes.Add(0x00);
                    respBytes.Add(0x00);
                    respBytes.AddRange(datas);
                }
                else if (reqBytes[13] == 0x00)//按字
                {
                    if (new byte[] { 0x9C, 0x9D, 0x90 }.Contains(code))
                    {
                        List<byte> datas = new List<byte>();
                        byte states = 0x00;
                        for (int i = 0; i < values.Length; i++)
                        {
                            states |= (byte)(values[i] << (i % 8));
                            if ((i + 1) % 8 == 0)
                            {
                                datas.Add(states);
                                states = 0x00;
                            }
                        }
                        // 响应数据长度+状态
                        respBytes.Add((byte)((datas.Count + 2) % 256));
                        respBytes.Add((byte)((datas.Count + 2) / 256 % 256));
                        respBytes.Add(0x00);
                        respBytes.Add(0x00);
                        respBytes.AddRange(datas);
                    }
                    else
                    {
                        // 响应数据长度+状态
                        respBytes.Add((byte)((count * 2 + 2) % 256));
                        respBytes.Add((byte)((count * 2 + 2) / 256 % 256));
                        respBytes.Add(0x00);
                        respBytes.Add(0x00);
                        for (int i = 0; i < values.Length; i++)
                        {
                            respBytes.Add((byte)(values[i] % 256));
                            respBytes.Add((byte)(values[i] / 256 % 256));
                        }
                    }
                }
                else
                {
                    respBytes.Add(0x02);
                    respBytes.Add(0x00);

                    respBytes.Add(0xC0);
                    respBytes.Add(0x50);
                    AppendMsg($" 异常：0x{result.ToString("X8")}");
                }
                AppendMsg($"响应:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
            // 成批写入
            else if (reqBytes[11] == 0x01 && reqBytes[12] == 0x14)
            {
                // 软元件编号
                uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[15], reqBytes[16], reqBytes[17], 0x00 }, 0);
                // 软元件代码
                byte code = reqBytes[18];
                string area_str = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                // 读取点数
                ushort count = BitConverter.ToUInt16(new byte[] { reqBytes[19], reqBytes[20] }, 0);

                // 字  D0  
                // 如果是按字请求位软元件，则按一个字16个地址算
                if (reqBytes[13] == 0x00 && new byte[] { 0x9C, 0x9D, 0x90 }.Contains(code))
                    count *= 16;

                string[] addrs = new string[count];
                for (int i = 0; i < count; i++)
                {
                    if (new byte[] { 0x9C, 0x9D }.Contains(code))
                    {
                        if (radix == 16)
                        {
                            addr = Convert.ToUInt32(reqBytes[17].ToString("X2") + reqBytes[16].ToString("X2") + reqBytes[15].ToString("X2"), 16);
                            addrs[i] = area_str + (addr + i).ToString("X");
                        }
                        else if (radix == 8)
                            addrs[i] = area_str + (((addr + i) % 8) + ((addr + i) / 8 * 10)).ToString();
                    }
                    else
                        addrs[i] = area_str + (addr + i).ToString();
                }
                AppendMsg($"请求地址:{string.Join(" ", addrs)}");

                // 写入数据
                int index = 21, bit_offset = 0;
                short[] datas = new short[count];
                int result = 0;
                for (int i = 0; i < count; i++)
                {
                    if (reqBytes[13] == 0x01)//位
                    {
                        if (i % 2 == 0)
                            datas[i] = (short)(((reqBytes[index] & (1 << 4)) != 0x00) ? 0x01 : 0x00);
                        else
                        {
                            datas[i] = (short)(((reqBytes[index] & 1) != 0x00) ? 0x01 : 0x00);
                            index++;
                        }
                    }
                    else if (reqBytes[13] == 0x00)// 字
                    {
                        if (new byte[] { 0x9C, 0x9D, 0x90 }.Contains(code))// 位存储
                        {
                            datas[i] = (short)((reqBytes[index] & (1 << bit_offset)) > 0 ? 0x01 : 0x00);
                            bit_offset++;
                            if (bit_offset % 8 == 0)
                            {
                                bit_offset = 0;
                                index++;
                            }
                        }
                        else//字存储
                        {
                            List<byte> wordBytes = reqBytes.GetRange(index, 2);
                            datas[i] = (BitConverter.ToInt16(wordBytes.ToArray(), 0));
                            index += 2;
                        }
                    }
                    result = axActProgType.SetDevice2(addrs[i], datas[i]);
                    AppendMsg($"{addrs[i]} - {datas[i]}\t");
                }
                Console.WriteLine("");
                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;
                respBytes.Add(0x02);
                respBytes.Add(0x00);
                if (result == 0)
                {
                    respBytes.Add(0x00);
                    respBytes.Add(0x00);
                }
                else
                {
                    respBytes.Add(0xC0);
                    respBytes.Add(0x50);
                    AppendMsg($"异常：0x{result.ToString("X8")}");
                    //Console.WriteLine("-- 异常：0x" + result.ToString("X8"));
                }

                AppendMsg($"响应:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
            // 随机读取
            else if (reqBytes[11] == 0x03 && reqBytes[12] == 0x04)
            {
                // 只有字操作
                // 字点数
                byte wCount = reqBytes[15];
                // 双字点数
                byte dwCount = reqBytes[16];


                int index = 17;
                List<string> addrs = new List<string>();
                for (int i = 0; i < wCount; i++)
                {
                    uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index], reqBytes[index + 1], reqBytes[index + 2], 0x00 }, 0);
                    // 软元件代码
                    byte code = reqBytes[index + 3];
                    string area_str = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                    if (new byte[] { 0x9C, 0x9D }.Contains(code))
                    {
                        if (radix == 16)
                        {
                            addr = Convert.ToUInt32(reqBytes[index + 2].ToString("X2") + reqBytes[index + 1].ToString("X2") + reqBytes[index].ToString("X2"), 16);
                            addrs.Add(area_str + addr.ToString("X"));
                        }
                        else if (radix == 8)
                            addrs.Add(area_str + ((addr % 8) + (addr / 8 * 10)).ToString());
                    }
                    else
                    {
                        string aStr = Area.FirstOrDefault(a => a.Item1 == code).Item2 + addr.ToString();
                        addrs.Add(aStr);
                    }
                    index += 4;
                }

                for (int i = 0; i < dwCount; i++)
                {
                    // 软元件编号
                    uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index], reqBytes[index + 1], reqBytes[index + 2], 0x00 }, 0);
                    // 软元件代码
                    byte code = reqBytes[index + 3];

                    string aStr = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                    if (new byte[] { 0x9C, 0x9D }.Contains(code))
                    {
                        addr = Convert.ToUInt32(reqBytes[index + 2].ToString("X2") + reqBytes[index + 1].ToString("X2") + reqBytes[index].ToString("X2"), 16);
                        addrs.Add(aStr + addr.ToString());
                        addrs.Add(aStr + (addr + radix).ToString("X"));
                    }
                    else
                    {
                        addrs.Add(aStr + addr.ToString());
                        if (code == 0x90)
                            addr += 16;
                        else
                            addr += 1;
                        addrs.Add(aStr + addr.ToString());
                    }
                    index += 4;
                }

                AppendMsg($"请求地址:{string.Join(" ", addrs)}");

                int count = wCount + dwCount * 2;
                short[] values = new short[count];

                int result = 0;
                for (int i = 0; i < addrs.Count; i++)
                {
                    result = axActProgType.ReadDeviceBlock2(addrs[i], 1, out short v);
                    values[i] = v;
                }

                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;

                ushort len = (ushort)(count * 2 + 2);
                if (result == 0)
                {
                    respBytes.AddRange(BitConverter.GetBytes(len));

                    respBytes.Add(0x00);
                    respBytes.Add(0x00);

                    for (int i = 0; i < count; i++)
                    {
                        respBytes.AddRange(BitConverter.GetBytes(values[i]));
                    }
                }
                else
                {
                    respBytes.Add(0x02);
                    respBytes.Add(0x00);

                    respBytes.Add(0xC0);
                    respBytes.Add(0x50);
                    AppendMsg($"异常：0x{result.ToString("X8")}");
                }
                AppendMsg($"响应:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());

            }
            // 随机写入
            else if (reqBytes[11] == 0x02 && reqBytes[12] == 0x14)
            {
                int bit_count = reqBytes[15];
                int w_count = reqBytes[15];
                int dw_count = reqBytes[16];
                int result = 0;
                if (reqBytes[13] == 0x01)// 位
                {
                    int index = 16;
                    for (int i = 0; i < bit_count; i++)
                    {
                        uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index], reqBytes[index + 1], reqBytes[index + 2], 0x00 }, 0);
                        // 软元件代码
                        byte code = reqBytes[index + 3];

                        string area_str = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                        if (new byte[] { 0x9C, 0x9D }.Contains(code))
                        {
                            if (radix == 16)
                            {
                                addr = Convert.ToUInt32(reqBytes[index + 2].ToString("X2") + reqBytes[index + 1].ToString("X2") + reqBytes[index].ToString("X2"), 16);
                                area_str += addr.ToString("X");
                            }
                            else if (radix == 8)
                                area_str += ((addr % 8) + (addr / 8 * 10)).ToString();
                        }
                        else
                        {
                            area_str = Area.FirstOrDefault(a => a.Item1 == code).Item2 + addr.ToString();
                        }
                        short v = reqBytes[index + 4];
                        result = axActProgType.SetDevice2(area_str, v);
                        AppendMsg($"{area_str}->{v}");

                        index += 5;
                    }
                }
                else//字
                {
                    int index = 17;
                    // 写入wCount个字
                    for (int k = 0; k < w_count; k++)
                    {
                        // 软元件编号
                        uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index], reqBytes[index + 1], reqBytes[index + 2], 0x00 }, 0);
                        // 软元件代码
                        byte code = reqBytes[index + 3];
                        string area_str = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                        if (new byte[] { 0x9C, 0x9D }.Contains(code))
                        {
                            if (radix == 16)
                            {
                                addr = Convert.ToUInt32(reqBytes[index + 2].ToString("X2") + reqBytes[index + 1].ToString("X2") + reqBytes[index].ToString("X2"), 16);
                                area_str += addr.ToString("X");
                            }
                            else if (radix == 8)
                                area_str += ((addr % 8) + (addr / 8 * 10)).ToString();
                        }
                        else
                        {
                            area_str = Area.FirstOrDefault(a => a.Item1 == code).Item2 + addr.ToString();
                        }
                        index += 4;
                        // 数据
                        short v = BitConverter.ToInt16(reqBytes.GetRange(index, 2).ToArray(), 0);
                        index += 2;

                        if (new byte[] { 0x9C, 0x9D, 0x90 }.Contains(code))
                            area_str = "K4" + area_str;
                        result = axActProgType.SetDevice2(area_str, v);
                        AppendMsg(area_str + "->" + v + "  " + result.ToString("X"));
                    }
                    // 写dwCount个双字
                    for (int i = 0; i < dw_count; i++)
                    {
                        // 软元件编号
                        uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index], reqBytes[index + 1], reqBytes[index + 2], 0x00 }, 0);
                        // 软元件代码
                        byte code = reqBytes[index + 3];
                        string aStr = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                        string area_temp = "";
                        if (new byte[] { 0x9C, 0x9D }.Contains(code))
                        {
                            addr = Convert.ToUInt32(reqBytes[index + 2].ToString("X2") + reqBytes[index + 1].ToString("X2") + reqBytes[index].ToString("X2"), 16);
                            area_temp += "K4" + aStr + addr.ToString("X");
                            area_temp += "\n" + "K4" + aStr + (addr + radix).ToString("X");
                        }
                        else if (code == 0x90)
                        {
                            area_temp = "K4" + aStr + addr.ToString();
                            addr += 16;
                            area_temp = "\n" + "K4" + aStr + addr.ToString();
                        }
                        else
                        {
                            area_temp += aStr + addr.ToString();
                            addr += 1;
                            area_temp += "\n" + aStr + addr.ToString();
                        }
                        index += 4;
                        // 数据
                        short[] v = new short[2];
                        v[0] = BitConverter.ToInt16(reqBytes.GetRange(index, 2).ToArray(), 0);
                        index += 2;

                        v[1] = BitConverter.ToInt16(reqBytes.GetRange(index, 2).ToArray(), 0);
                        index += 2;

                        result = axActProgType.WriteDeviceRandom2(area_temp, 2, ref v[0]);
                        AppendMsg(area_temp + "->" + string.Join(" ", v) + "  " + result.ToString("X"));
                    }
                }

                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;
                respBytes.Add(0x02);
                respBytes.Add(0x00);
                if (result == 0)
                {
                    respBytes.Add(0x00);
                    respBytes.Add(0x00);
                }
                else
                {
                    respBytes.Add(0xC0);
                    respBytes.Add(0x50);
                    AppendMsg($"异常：0x{result.ToString("X8")}");
                }
                AppendMsg($"响应:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
            // 多块成批读取
            else if (reqBytes[11] == 0x06 && reqBytes[12] == 0x04)
            {
                // 字点数
                byte wCount = reqBytes[15];
                // 位点数
                byte bCount = reqBytes[16];

                int index = 17;
                List<byte> dataBytes = new List<byte>();
                // 字处理
                for (int k = 0; k < wCount; k++)
                {
                    // 软元件编号
                    uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index++], reqBytes[index++], reqBytes[index++], 0x00 }, 0);
                    // 软元件代码
                    byte code = reqBytes[index++];
                    string aStr = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                    ushort count = BitConverter.ToUInt16(new byte[] { reqBytes[index++], reqBytes[index++] }, 0);

                    short[] values = new short[count];

                    string[] addrs = new string[count];
                    for (int i = 0; i < count; i++)
                    {
                        addrs[i] = aStr + (addr + i).ToString();
                    }

                    AppendMsg($"请求地址:{string.Join(" ", addrs)}");
                    int result = axActProgType.ReadDeviceRandom2(string.Join("\n", addrs), count, out values[0]);
                    if (result == 0)
                    {
                        foreach (var item in values)
                        {
                            dataBytes.AddRange(BitConverter.GetBytes(item));
                        }
                    }
                    else
                    {
                        AppendMsg($"异常：0x{result.ToString("X8")}");
                    }
                }
                // 位处理
                for (int k = 0; k < bCount; k++)
                {
                    // 软元件编号
                    uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index++], reqBytes[index++], reqBytes[index++], 0x00 }, 0);
                    // 软元件代码
                    byte code = reqBytes[index++];
                    string aStr = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                    ushort count = BitConverter.ToUInt16(new byte[] { reqBytes[index++], reqBytes[index++] }, 0);

                    short[] values = new short[count * 16];

                    string[] addrs = new string[count * 16];
                    for (int i = 0; i < count * 16; i++)
                    {
                        if (new byte[] { 0x9C, 0x9D }.Contains(code))
                            addrs[i] = aStr + (addr + i).ToString("X");
                        else
                            addrs[i] = aStr + (addr + i).ToString();
                    }

                    AppendMsg($"请求地址:{string.Join(" ", addrs)}");
                    int result = axActProgType.ReadDeviceRandom2(string.Join("\n", addrs), count, out values[0]);

                    if (result == 0)
                    {
                        for (int i = 0; i < count * 16; i++)
                        {
                            if (i % 8 == 0)
                            {
                                byte b = 0x00;
                                dataBytes.Add(b);
                            }
                            dataBytes[dataBytes.Count - 1] |= (byte)(values[i] << (i % 8));
                        }
                    }
                    else
                    {
                        AppendMsg($"异常：0x{result.ToString("X8")}");
                    }
                }

                // 
                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;
                respBytes.AddRange(BitConverter.GetBytes((ushort)(dataBytes.Count + 2)));

                respBytes.Add(0x00);
                respBytes.Add(0x00);

                respBytes.AddRange(dataBytes);

                AppendMsg($"响应:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
            // 多块成批写入
            else if (reqBytes[11] == 0x06 && reqBytes[12] == 0x14)
            {
                // 字点数
                byte wCount = reqBytes[15];
                // 位点数
                byte bCount = reqBytes[16];

                int index = 17;
                int result = 0;
                for (int i = 0; i < wCount; i++)
                {
                    // 软元件编号
                    uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index], reqBytes[index + 1], reqBytes[index + 2], 0x00 }, 0);
                    // 软元件代码
                    byte code = reqBytes[index + 3];
                    string aStr = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                    string area_temp = "";
                    ushort count = BitConverter.ToUInt16(new byte[] { reqBytes[index + 4], reqBytes[index + 5] }, 0);
                    index += 6;
                    for (int j = 0; j < count; j++)
                    {
                        var v = BitConverter.ToInt16(reqBytes.GetRange(index, 2).ToArray(), 0);
                        area_temp = aStr + (addr + j).ToString();
                        result = axActProgType.WriteDeviceRandom2(area_temp, 1, ref v);
                        AppendMsg($"{area_temp} -> {v}");
                        index += 2;
                    }
                }
                for (int i = 0; i < bCount; i++)
                {
                    // 软元件代码
                    byte code = reqBytes[index + 3];
                    string aStr = Area.FirstOrDefault(a => a.Item1 == code).Item2;
                    string area_temp = "";
                    ushort count = BitConverter.ToUInt16(new byte[] { reqBytes[index + 4], reqBytes[index + 5] }, 0);
                    count *= 16;
                    int bit_offset = 0, byte_offset = 0;
                    for (int j = 0; j < count; j++)
                    {
                        // 软元件编号
                        uint addr = BitConverter.ToUInt32(new byte[] { reqBytes[index], reqBytes[index + 1], reqBytes[index + 2], 0x00 }, 0);
                        if (new byte[] { 0x9C, 0x9D }.Contains(code))
                        {
                            if (radix == 16)
                            {
                                addr = Convert.ToUInt32(reqBytes[index + 2].ToString("X2") + reqBytes[index + 1].ToString("X2") + reqBytes[index].ToString("X2"), 16);
                                area_temp = aStr + (addr + j).ToString("X");
                            }
                            else if (radix == 8)
                                area_temp = aStr + (((addr + j) % 8) + ((addr + j) / 8 * 10)).ToString();
                        }
                        else
                            area_temp = aStr + (addr + j).ToString();

                        var v = (reqBytes[index + 6 + byte_offset] & (1 << bit_offset)) > 0 ? 1 : 0;
                        AppendMsg($"{area_temp} -> {v}");
                        axActProgType.SetDevice2(area_temp, (short)v);
                        bit_offset++;
                        if (bit_offset % 8 == 0)
                        {
                            bit_offset = 0;
                            byte_offset++;
                        }
                    }
                    index += 6 + count / 8;
                }

                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;
                respBytes.Add(0x02);
                respBytes.Add(0x00);
                if (result == 0)
                {
                    respBytes.Add(0x00);
                    respBytes.Add(0x00);
                }
                else
                {
                    respBytes.Add(0xC0);
                    respBytes.Add(0x50);

                    AppendMsg($"异常：0x{result.ToString("X8")}");
                }
                AppendMsg($"响应:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
            // 远程RUN
            else if (reqBytes[11] == 0x01 && reqBytes[12] == 0x10)
            {
                int code = axActProgType.SetCpuStatus(0);

                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;
                respBytes.Add(0x02);
                respBytes.Add(0x00);

                respBytes.Add(0x00);
                respBytes.Add(0x00);

                AppendMsg($"响应:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
            // 远程STOP
            else if (reqBytes[11] == 0x02 && reqBytes[12] == 0x10)
            {
                int code = axActProgType.SetCpuStatus(1);

                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;
                respBytes.Add(0x02);
                respBytes.Add(0x00);

                respBytes.Add(0x00);
                respBytes.Add(0x00);

                AppendMsg($"请求:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
            // CPU Type
            else if (reqBytes[11] == 0x01 && reqBytes[12] == 0x01)
            {
                int result = axActProgType.GetCpuType(out string name, out int code);

                List<byte> respBytes = reqBytes.GetRange(0, 7);
                respBytes[0] += 0x80;
                respBytes.Add(0x14);
                respBytes.Add(0x00);

                respBytes.Add(0x00);
                respBytes.Add(0x00);

                if (name.Length < 16)
                    name.PadRight(16 - name.Length, (char)0x20);
                respBytes.AddRange(Encoding.Default.GetBytes(name));
                respBytes.Add((byte)(code % 256));
                respBytes.Add((byte)(code / 256 % 256));

                AppendMsg($"请求:{string.Join(" ", respBytes.Select(b => b.ToString("X2")))}");
                clientSocket.Send(respBytes.ToArray());
            }
        }

        List<(byte, string)> Area = new List<(byte, string)>() {
            (0x9C,"X"),
            (0x9D,"Y"),
            (0x90,"M"),
            (0x92,"L"),
            (0x98,"S"),
            (0xA0,"B"),
            (0x93,"F"),
            (0xC1,"TS"),
            (0xC0,"TC"),
            (0xC2,"TN"),
            (0xC4,"CS"),
            (0xC3,"CC"),
            (0xC5,"CN"),
            (0xA8,"D"),
            (0xB4,"W"),
            (0xAF,"R"),
            (0xB0,"ZR"),
        };
        /// <summary>
        /// 消息文本框
        /// </summary>
        /// <param name="msg"></param>
        private void AppendMsg(string msg)
        {
            rtbMsg.BeginInvoke((MethodInvoker)delegate
            {
                rtbMsg.AppendText($"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")} {msg}\n");
            });
        }

        /// <summary>
        /// 关闭窗体
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void FrmServer_FormClosed(object sender, FormClosedEventArgs e)
        {
            axActProgType.Close();
        }
    }
}
