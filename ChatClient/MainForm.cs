using System;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ChatClient
{
    public partial class MainForm : Form
    {
        CancellationTokenSource cts = new CancellationTokenSource();
        public MainForm()
        {
            InitializeComponent();
            Text = $"{Text}---{LoginForm.Nickname}";

            // 1.绑定在线用户
            lbOnlineUsers.DataSource = LoginForm.OnlineUsers;

            // 2.等待接收其他用户发送的消息
            Task.Run(() =>
            {
                while (!cts.IsCancellationRequested)
                {
                    byte[] buffer = new byte[LoginForm.SocketClient.Available];
                    int len = LoginForm.SocketClient.Receive(buffer);
                    if (len > 0)
                    {
                        string msg = Encoding.UTF8.GetString(buffer);
                        // 2.1.处理在线用户列表
                        if (msg.Contains("||||"))
                        {
                            // 2.1.1.记录原来的列表选中是哪一项
                            string selectedUser = null;
                            if (lbOnlineUsers.SelectedItem != null)
                                selectedUser = lbOnlineUsers.SelectedItem.ToString();

                            // 2.1.2.再重新绑定列表
                            string[] users = msg.Split(new string[] { "||||" }, StringSplitOptions.RemoveEmptyEntries);
                            lbOnlineUsers.DataSource = null;
                            lbOnlineUsers.DataSource = users.Where(u => u != LoginForm.Nickname).ToArray();

                            // 2.1.3.再选中原来的用户
                            if (selectedUser != null)
                                lbOnlineUsers.SelectedItem = selectedUser;
                        }
                        // 2.2 展示消息
                        else
                        {
                            Invoke(new Action(() =>
                            {
                                if (msg.StartsWith(LoginForm.Nickname))
                                {
                                    rtbContent.SelectionAlignment = HorizontalAlignment.Right;
                                    rtbContent.SelectionRightIndent = 2;
                                    rtbContent.SelectionBackColor = Color.Blue;
                                    rtbContent.SelectionColor = Color.White;
                                    rtbContent.AppendText(msg + "\r\n\r\n");
                                }
                                else
                                {
                                    rtbContent.SelectionAlignment = HorizontalAlignment.Left;
                                    rtbContent.SelectionIndent = 2;
                                    if (msg.StartsWith("通知"))
                                    {
                                        rtbContent.SelectionBackColor = Color.White;
                                        rtbContent.SelectionColor = Color.Red;
                                    }
                                    else
                                    {
                                        rtbContent.SelectionBackColor = Color.White;
                                        rtbContent.SelectionColor = Color.Black;
                                    }
                                    rtbContent.AppendText(msg + "\r\n\r\n");
                                }
                            }));
                        }
                    }
                }
            }, cts.Token);
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMessage.Text))
            {
                MessageBox.Show("请输入消息，再发送", "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtMessage.Focus();
                return;
            }

            if (lbOnlineUsers.SelectedItem == null)
            {
                MessageBox.Show("请选择在线用户列表，再发送消息", "错误提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (LoginForm.SocketClient.Connected)
                LoginForm.SocketClient.Send(Encoding.UTF8.GetBytes($"2||||{LoginForm.Nickname}||||{lbOnlineUsers.SelectedItem}||||{txtMessage.Text}"));

            txtMessage.Text = string.Empty;
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (LoginForm.SocketClient.Connected)
            {
                LoginForm.SocketClient.Send(Encoding.UTF8.GetBytes($"3||||{LoginForm.Nickname}"));

                cts.Cancel();// 取消任务
                LoginForm.SocketClient.Disconnect(false);
                LoginForm.SocketClient.Close();
            }
        }
    }
}
