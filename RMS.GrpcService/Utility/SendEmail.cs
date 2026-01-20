using RMS.Utility.Models;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace RMS.GrpcService.Utility
{
    public class SendEmail
    {
        public static OtpTracker Email(SendEmailVM sendEmailVM)
        {
            OtpTracker ot = new OtpTracker();
            try
            {
                var template = sendEmailVM.Template;
                var tmpemail = sendEmailVM.Handlebars;
                bool flage = false;
                ot.OtpTrackerId = Guid.NewGuid();
                if (ot.User != null)
                    ot.User.UserId = sendEmailVM.UserId;
                ot.Code = sendEmailVM.Otp;
                ot.FromEmail = "youremail@gmail.com";
                ot.ToEmail = sendEmailVM.Email;
                ot.Purpose = sendEmailVM.Purpose;
                ot.IsSendBy = sendEmailVM.Type;
                ot.DateCreated = DateTime.Now;
                ot.CcList = null;
                ot.Context = sendEmailVM.Handlebars;
                using (var client = new SmtpClient("smtp.gmail.com", 587))
                {
					client.UseDefaultCredentials = false;
					client.EnableSsl = true;
					client.Credentials = new NetworkCredential("youremail@gmail.com", "password");
                    var from = new MailAddress("youremail@gmail.com", "RMS");
                    var to = new MailAddress(sendEmailVM.Email!, sendEmailVM.Name);
                    using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(tmpemail!)))
                    {
                        using (var message = new MailMessage(from, to))
                        {

                            using (var view = new AlternateView(stream))
                            {
                                view.ContentType = new ContentType("text/html; charset=utf-8");
                                message.Subject = $"Account {sendEmailVM.Purpose.ToString()}";
                                message.Body = "";
                                message.AlternateViews.Add(view);
                                client.Send(message);
                                flage = true;
                            }
                        }
                    }
                }
                ot.IsSend = flage;
                return ot;
            }
            catch (Exception ex)
            {
                ot.Error = Convert.ToString(ex);
            }
            return ot;
        }
    }
}
