using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ChatClient
{
    public partial class LoginForm : Form
    {
        /// <summary>
        /// 客户端实例
        /// </summary>
        public static Socket SocketClient { get; } = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        /// <summary>
        /// 登录使用的昵称
        /// </summary>
        public static string Nickname { get; private set; }
        /// <summary>
        /// 在线用户列表
        /// </summary>
        public static string[] OnlineUsers { get; private set; }

        public LoginForm()
        {
            InitializeComponent();
        }

        #region 登录
        private async void btnLogin_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNickname.Text))
            {
                MessageBox.Show("昵称不能为空！", "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                SocketClient.Connect(new IPEndPoint(IPAddress.Parse(txtIP.Text), int.Parse(txtPort.Text)));
                SocketClient.Send(Encoding.UTF8.GetBytes($"1||||{txtNickname.Text}"));

                string msg = await ReceiveMessage(); // await只能等待Task或Task<T>

                if (msg == "昵称重复")
                {
                    MessageBox.Show("昵称重复，请重新输入！", "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                else
                {
                    string[] users = msg.Split(new string[] { "||||" }, StringSplitOptions.RemoveEmptyEntries);
                    OnlineUsers = users.Where(u => u != txtNickname.Text).ToArray();
                    Nickname = txtNickname.Text;
                    DialogResult = DialogResult.OK;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }
        #endregion

        #region 接受消息处理昵称重复
        private Task<string> ReceiveMessage()
        {
            return Task.Run(() =>
            {
                while (true)
                {
                    byte[] buffer = new byte[SocketClient.Available];
                    int len = SocketClient.Receive(buffer);

                    if (len > 0)
                        return Encoding.UTF8.GetString(buffer);
                }
            });
        }

        #endregion
    }
}
