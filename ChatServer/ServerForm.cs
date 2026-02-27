using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ChatServer
{
    public partial class ServerForm : Form
    {
        /// <summary>
        /// 服务器实例
        /// </summary>
        private Socket socketServer = null;
        /// <summary>
        /// 客户端列表
        /// </summary>
        private List<User> clients = new List<User>();

        private CancellationTokenSource cts = null;

        public ServerForm()
        {
            InitializeComponent();
        }

        #region 启动或停止服务器
        private void btnStart_Click(object sender, EventArgs e)
        {
            try
            {
                if (btnStart.Text == "启动")
                {
                    StartServer();
                }
                else
                {
                    StopServer();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }
        #endregion

        #region 启动服务器
        private void StartServer()
        {
            // 1.创建服务器，绑定IP和端口，发起侦器
            socketServer = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            // IPAddress.Any  127.0.0.1  localhost 192.168.204.65
            socketServer.Bind(new IPEndPoint(IPAddress.Parse(txtIP.Text), int.Parse(txtPort.Text)));
            socketServer.Listen(100);  

            // 2.更改控件状态
            btnStart.Text = "停止";
            txtIP.Enabled = false;
            txtPort.Enabled = false;

            cts = new CancellationTokenSource();
            Task.Run(async () =>
            {
                // 3.循环等待用户连接
                while (!cts.IsCancellationRequested)
                {
                    // 3.1.拿一个客户端
                    // Socket是套接字，即可以充当服务器，也可以充当客户端，充当服务器相当于TcpListener，充当了客户端相当于TcpClient。
                    // await关键字两个好处：1。让代码执行有顺序  2。提高用户体验，表现在窗体不阻塞，不卡顿。
                    Socket socketClient = await socketServer.AcceptAsync();

                    // 3.2.处理此客户端请求
                    ProcessClient(socketClient);
                }
            }, cts.Token);

            // 可以把循环等待用户连接封装成方法DoWork
            //Task.Run(DoWork, cts.Token);
        }

        private async void DoWork()
        {
            // 3.循环等待用户连接
            while (!cts.IsCancellationRequested)
            {
                // 3.1.拿一个客户端
                // Socket是套接字，即可以充当服务器，也可以充当客户端，充当服务器相当于TcpListener，充当了客户端相当于TcpClient。
                Socket socketClient = await socketServer.AcceptAsync(); //socketServer.Accept();

                // 3.2.处理此客户端请求
                ProcessClient(socketClient);
            }
        }
        #endregion

        #region 处理客户端请求
        private void ProcessClient(Socket socketClient)
        {
            Task.Run(() =>
            {
                while (socketClient.Connected)
                {
                    byte[] buffer = new byte[socketClient.Available];
                    int len = socketClient.Receive(buffer);

                    if (len > 0)
                    {
                        // 登录时，消息格式：1||||昵称
                        // 聊天时，消息格式：2||||发送者昵称||||接收者昵称||||你好呀
                        // 退出时，消息格式：3||||昵称
                        string[] messages = Encoding.UTF8.GetString(buffer).Split(new string[] { "||||" }, StringSplitOptions.RemoveEmptyEntries);
                        // A.客户端登录时广播
                        if (messages[0] == "1")
                        {
                            if (clients.FindIndex((u) => u.Nickname == messages[1]) != -1)
                                socketClient.Send(Encoding.UTF8.GetBytes("昵称重复"));
                            else
                            {
                                clients.Add(new User() { Nickname = messages[1], Client = socketClient });
                                // 通知客户端用户列表变化了，数据格式：zs||||ls||||ww  客户端消息列表
                                BroadcastOnline(clients);
                            }
                        }
                        // B.转发客户端消息到另外一个客户端
                        else if (messages[0] == "2")
                        {
                            Socket socket1 = clients.Find((u) => u.Nickname == messages[1]).Client; // 发送者
                            Socket socket2 = clients.Find((u) => u.Nickname == messages[2]).Client;// 接收者

                            // 发送者和接收者都必须在线
                            if (socket1.Connected && socket2.Connected)
                            {
                                socket2.Send(Encoding.UTF8.GetBytes($"{messages[1]}：{messages[3]}"));
                                socket1.Send(Encoding.UTF8.GetBytes($"{messages[1]}：{messages[3]}"));
                            }
                        }
                        // C. 客户端退出时广播
                        else if (messages[0] == "3")
                        {
                            int index = clients.FindIndex(u => u.Nickname == messages[1]);
                            if (index != -1)
                            {
                                clients.RemoveAt(index);
                            }
                            BroadcastOnline(clients);
                        }
                    }
                }
            });
        }
        #endregion

        #region 广播在线列表
        private void BroadcastOnline(List<User> clients)
        {
            string str = string.Empty;
            for (int i = 0; i < clients.Count; i++)
            {
                str += clients[i].Nickname + "||||";
            }

            BoradcastMessage(str);
        }
        #endregion

        #region 停止服务器
        private void StopServer()
        {
            if (socketServer != null)
            {
                // 关闭前通知
                if (clients.Count > 0)
                    BoradcastMessage("通知：聊天服务器关闭，请退出聊天室！");

                cts?.Cancel();// 取消任务
                socketServer.Close();
                socketServer = null;

                btnStart.Text = "启动";
                txtIP.Enabled = true;
                txtPort.Enabled = true;
            }
        }
        #endregion

        #region 广播消息
        private void btnSend_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMessage.Text))
            {
                MessageBox.Show("请输入广播的消息，再发送！", "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (socketServer == null)
            {
                MessageBox.Show("启动服务器，再发送！", "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            BoradcastMessage(txtMessage.Text);
            txtMessage.Text = string.Empty;
        }

        private void BoradcastMessage(string str)
        {
            for (int i = 0; i < clients.Count; i++)
            {
                Socket socketClient = clients[i].Client;
                if (socketClient.Connected)
                    socketClient.Send(Encoding.UTF8.GetBytes(str));
            }
        }
        #endregion

        #region 窗体关闭前处理
        private void ServerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopServer();
        }
        #endregion
    }
}
