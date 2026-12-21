using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using FrankingPay.Core.Mail;

namespace FrankingPay.UI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ZohoMailSettings.Email = ConfigurationManager.AppSettings["ZohoEmail"];
            ZohoMailSettings.AppPassword = ConfigurationManager.AppSettings["ZohoAppPassword"];
            ZohoMailSettings.OtpSenderEmail = ConfigurationManager.AppSettings["ZohoOtpSenderEmail"];
        }
    }
}
