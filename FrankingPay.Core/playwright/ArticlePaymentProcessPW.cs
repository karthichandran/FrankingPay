using Anticaptcha_example.Api;
using FrankingPay.Core.Selenium;
using HtmlAgilityPack;
using Microsoft.Playwright;
using Newtonsoft.Json;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Winnovative;
using System.IO;
using FrankingPay.Core.Helper;

namespace FrankingPay.Core.playwright
{
    public class ArticlePaymentProcessPW
    {
        private IPage page;
        static BankAccountDetailsDto _bankLogin;

        public ArticlePaymentProcessPW()
        { 
        }

        public async Task PageSetupAsync()
        {
            // Initialize Playwright
            var playwright = await Playwright.CreateAsync();

            // Launch browser (Chromium is usually preferred for WebView2 integration)
            var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions() { Headless = false, SlowMo = 400, Timeout = 90000, Channel = "chrome" });
            var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                IsMobile = false,
                Permissions = Array.Empty<string>(),
                AcceptDownloads = true
            });
            page = await context.NewPageAsync();
        }

        public async Task<Dictionary<string, string>> ProcessArticle(ArticleFeedModel model, bool isArticle5E, string downloadPath, string fileName, string transactionId, string ddoOffice, string key)
        {

            //_bankLogin = new BankAccountDetailsDto
            //{
            //    UserName = "VidyaBIZ2Ganesh",
            //    UserPassword = "Bizservices@123"
            //};

            _bankLogin = new BankAccountDetailsDto
            {
                UserName = "VidyaBIZ2Sriram",
                UserPassword = "Bizservices@123"
            };

           
            try
            {
                FeedStaticData(model, isArticle5E);
                if (!string.IsNullOrEmpty(ddoOffice))
                    model.DDO_Office = ddoOffice;
                string remark = (isArticle5E) ? transactionId + "_Article_5E" : transactionId + "_Article_22";

                await PageSetupAsync();
                var challan =await FillArticle5E( model, key);
                DeleteOTP();
                var status = await ProcessToBank(remark);
                if (!status)
                    return new Dictionary<string, string>();

                //  ProcessToBank_hdfc(webDriver);

                //var challan = "CR0721003000526885";
                //NavigateToPrint(webDriver, challan);
                fileName = fileName + "_" + challan;
                string transactionNo =await GeneratePDFAsync( downloadPath, fileName);
                await page.CloseAsync();


                Dictionary<string, string> challanDet = new Dictionary<string, string>();
                challanDet.Add("challan", challan);
                challanDet.Add("transactionNo", transactionNo);
                challanDet.Add("fileName", fileName + ".pdf");

                return challanDet;
            }
            catch (Exception ex)
            {
                await page.CloseAsync();
                throw ex;
            }
        }


        private async Task<string> FillArticle5E( ArticleFeedModel model, string key)
        {

            try
            {

                await page.GotoAsync("https://k2.karnataka.gov.in/wps/portal/Khajane-II/Scope/Remittance/ChallanGeneration/", new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded
                });

                var firstNameElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:firstName']");
                await firstNameElm.FillAsync(model.FirstName.Trim());

                if (!string.IsNullOrEmpty(model.MiddleName))
                {
                    var middleNameElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:middleName']");
                    await middleNameElm.FillAsync(model.MiddleName.Trim());
                }
                var lastNameElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:lastName']");
                await lastNameElm.FillAsync(model.LastName.Trim());

                var addressElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:address']");
                await addressElm.FillAsync(model.Address);

                var mobileElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:phnNo']");
                await mobileElm.FillAsync(model.MobileNo);

                var categoryElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:category']");
                await categoryElm.SelectOptionAsync(new SelectOptionValue { Label = model.Category });
                await page.WaitForTimeoutAsync(500);

                //await page.Locator("#mat-select-8").ClickAsyncAsync();//7
                //                                                 //await page.Locator("#mat-option").GetByText("Schedule B").ClickAsyncAsync();
                //await page.Locator("mat-option", new() { HasText = "Schedule B" }).ClickAsyncAsync();

                var districtElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:district']");
                await districtElm.SelectOptionAsync(new SelectOptionValue { Label = model.District.ToUpper() });
                await page.WaitForTimeoutAsync(500);

                var departmentElm = page.Locator("#tags");
                await departmentElm.FillAsync(model.Department);
                await page.WaitForTimeoutAsync(500);
                ////*[@id="ui-id-436"]
                var departmentPopupElm = page.Locator("//div[contains(.,'DEPARTMENT OF STAMPS AND REGISTRATION')]");
                await departmentPopupElm.ClickAsync();

                var ddo_officeElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:ddoOfc']");
                await ddo_officeElm.SelectOptionAsync(new SelectOptionValue { Value = model.DDO_Office });
                //  await page.WaitForTimeoutAsync(3000);

                var purposeElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:purpose']");
                await purposeElm.SelectOptionAsync(new SelectOptionValue { Value = model.Purpose });

                var subPurposeElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:subprps']");
                await subPurposeElm.SelectOptionAsync(new SelectOptionValue { Value = model.SubPurpose });
                await page.WaitForTimeoutAsync(500);

                var amountElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:amount2']");
                await amountElm.ClearAsync();
                await amountElm.FillAsync(model.Amount);
              

                //ClickAsync Add button
                var addElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:addtemp']");
                await addElm.ClickAsync();
                await page.WaitForTimeoutAsync(500);

                var mopElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:modeOfPayment']");
                await mopElm.SelectOptionAsync(new SelectOptionValue { Label = model.ModeOfPayment });
                await page.WaitForTimeoutAsync(500);

                var amt = Convert.ToDecimal(model.Amount);
                if (amt >= 50000 && model.SubPurpose == "12317")
                {                    
                    var panDdl = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:selectonePanTan']");
                    await panDdl.SelectOptionAsync(new SelectOptionValue { Label = "PAN Number" });
                   
                   
                    var panElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:pancard']");
                    await panElm.FillAsync(model.PanTan);
                    await page.WaitForTimeoutAsync(500);
                }

                var ePayElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:gtwyorbankTyp']");
                await ePayElm.SelectOptionAsync(new SelectOptionValue { Label = model.TypeOf_e_payment });
                 await page.WaitForTimeoutAsync(500);

                var bankElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:gtwyorbank']");
                await bankElm.SelectOptionAsync(new SelectOptionValue { Label = model.Bank });
                 await page.WaitForTimeoutAsync(500);

                EventHandler<IDialog> dialogHandler = null;
                dialogHandler = async (_, dialog) =>
                {
                    await dialog.AcceptAsync();
                    page.Dialog -= dialogHandler; // Unsubscribe right after handling it once
                };

                // 2. Subscribe to the event
                page.Dialog += dialogHandler;

                //ClickAsync submit button
                var submitElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:submit_id']");
                await submitElm.ClickAsync();
                try
                {


                    // Note : first name cleared automatically so fill again
                    firstNameElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:firstName']");
                    await firstNameElm.ClearAsync();
                    await firstNameElm.FillAsync(model.FirstName.Trim());
                    await page.WaitForTimeoutAsync(1000);

                    amountElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:amount2']");
                    await amountElm.ClearAsync();
                    await amountElm.FillAsync(model.Amount);
                    await page.WaitForTimeoutAsync(1000);

                    submitElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanForm:submit_id']");
                    await submitElm.ClickAsync();
                    await page.WaitForTimeoutAsync(1000);

                }
                catch (Exception ex) { }

                //var captcha = page.Locator(By.Id("viewns_Z7_48CC1OC0O0VID0QCG60F962085_:printForm:captchaText")).Text;

                var captcha = await ReadCaptchaAsync( key);
                if (captcha == "")
                {
                    MessageBoxResult result = MessageBox.Show("Please fill the captcha and press OK button.", "Confirmation",
                                                     MessageBoxButton.OK, MessageBoxImage.Asterisk,
                                                     MessageBoxResult.OK, MessageBoxOptions.DefaultDesktopOnly);
                }
                else
                {

                    var captchaInputElm = page.Locator("#txt_Captcha");
                    await captchaInputElm.FillAsync(captcha);
                    await page.WaitForTimeoutAsync(2000);
                }

                //ClickAsync Confirm button
                var confirmElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:printForm:j_id_35']");
                await confirmElm.ClickAsync();
                 await page.WaitForTimeoutAsync(2000);

                ////*[@id="viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanConfirm"]/fieldset/table/tbody/tr[2]/td/p/b
                var challanNoTxt =await page.Locator("//*[@id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanConfirm']/fieldset/table/tbody/tr[2]/td/p/b").TextContentAsync();
                var challanno = challanNoTxt.Replace("\n\t", " ").Split(':')[1].Trim().Split(' ')[0];
                //ClickAsync Confirm button
                var okElm = page.Locator("[id='viewns_Z7_48CC1OC0O0VID0QCG60F962085_:challanConfirm:j_id_13']");
                await okElm.ClickAsync();
               await page.WaitForTimeoutAsync(1000);

                return challanno;
            }
            catch (Exception ex)
            {
                throw new Exception("Challan filling  Failed");
            }
        }
        
        private async Task<bool> ProcessToBank(string remark = "")
        {
            try
            {

                
                var payBtn = page.Locator("#CIB_11X_PROCEED");
                await payBtn.ClickAsync();
               
                var userIdTxt = page.Locator("#login-step1-userid");
                await userIdTxt.FillAsync(_bankLogin.UserName);
                var pwdTxt = page.Locator("[id='AuthenticationFG.ACCESS_CODE']");
                await pwdTxt.ClickAsync();
                await pwdTxt.FillAsync(_bankLogin.UserPassword);
                var proceedBtn = page.Locator("#VALIDATE_CREDENTIALS1");
                await proceedBtn.ClickAsync();

                //Applr remarks
               await page.WaitForTimeoutAsync(1000);
                if (!string.IsNullOrEmpty(remark))
                {
                    var remarkTxt = page.Locator("[id='TranRequestManagerFG.PMT_RMKS']");
                    await remarkTxt.FillAsync(remark);
                }
                //End remarks


                //var gridAuth = page.Locators(By.Id("TranRequestManagerFG.AUTH_MODES"));
                //gridAuth[1].ClickAsync();

                var continueBtn = page.Locator("#CONTINUE_PREVIEW");
                if (await continueBtn.CountAsync() > 0)
                {
                  await continueBtn.Nth(0).ClickAsync();
                    await page.WaitForTimeoutAsync(5000);
                    MessageDto otpObj = null;
                    for (var i = 0; i < 3; i++)
                    {
                         otpObj = GetOTP();
                        if (otpObj == null)
                            await page.WaitForTimeoutAsync(5000);
                        else
                            break;
                    }

                    if (otpObj == null || otpObj.Opt == 0)
                    {
                        //MessageBoxResult result = MessageBox.Show("Please fill the OTP and press OK button.", "Confirmation",
                        //                                 MessageBoxButton.OK, MessageBoxImage.Asterisk,
                        //                                 MessageBoxResult.OK, MessageBoxOptions.DefaultDesktopOnly);
                        return false;
                    }

                    var otpTxt = page.Locator("[id='TranRequestManagerFG.ONE_TIME_PASSWORD__']");
                    await otpTxt.FillAsync(otpObj.Opt.ToString());
                    DeleteOTP();
                }

                //ProcessGridData(webDriver);
                var submitBtn = page.Locator("#CONTINUE_SUMMARY");
                if (await submitBtn.CountAsync() > 0)
                {
                    await submitBtn.Nth(0).ClickAsync();
                }

                // var returnToPortalBtn = page.Locator("//input[@click='reDirectToPortalURL();']");
                var returnToPortalBtn = page.Locator("//input[@onclick='reDirectToPortalURL();']");
                await returnToPortalBtn.ClickAsync();
                 await page.WaitForTimeoutAsync(2000);

                return true;
            }
            catch (Exception ex)
            {
                ErrorLogger.Log(ex, "bank porcess");
                throw new Exception("bank process Failed.");
            }
        }
        public static MessageDto GetOTP()
        {
            HttpClient reproClient = new HttpClient();
            reproClient.BaseAddress = new Uri("https://prestigetdsapi.reproservices.in/api/");
            MessageDto msg = null;
            HttpResponseMessage response = new HttpResponseMessage();
            response = reproClient.GetAsync("Message/1").Result;

            if (response.IsSuccessStatusCode)
            {
                msg = JsonConvert.DeserializeObject<MessageDto>(response.Content.ReadAsStringAsync().Result);

            }
            return msg;
        }

        public static bool DeleteOTP()
        {
            HttpClient reproClient = new HttpClient();
            reproClient.BaseAddress = new Uri("https://prestigetdsapi.reproservices.in/api/");
            HttpResponseMessage response = new HttpResponseMessage();
            response = reproClient.DeleteAsync("Message/1").Result;

            if (response.IsSuccessStatusCode)
            {
                return true;
            }
            return false;
        }
        private static void FeedStaticData(ArticleFeedModel model, bool isArticle5e)
        {
            model.Address = "Prestige Falcon Towers 19 Brunton Road Bangalore 560025";
            model.Category = "Government";
            model.District = "Bengaluru Urban";
            model.Department = "Department of Stamps and Registration";
            //100011397  - SUB REGISTRAR OFFICE, SHANTHINAGAR
            model.DDO_Office = "100011441";  //actual  "Sub REGISTRAR OFFICE, SHIVAJINAGAR, Bangalore";
            model.Purpose = "48";// "Duty (Stamp Duty)";
            if (isArticle5e)
                model.SubPurpose = "12317";// "Agreement for sale of immoveable property [Article No. 5 (e)]";
            else
                model.SubPurpose = "12352";// "Counterpart or Duplicate [Article No. 22]";
            model.ModeOfPayment = "Netbanking";
            model.TypeOf_e_payment = "Direct Integration with Banks";
            model.Bank = "ICICI Bank";
            // model.Bank = "HDFC Bank";
        }

        private async Task<string> ReadCaptchaAsync( string key)
        {
            // Execute JavaScript in Playwright to extract the captcha image as a base64 string
            var script = @"
    () => {
        var img = document.getElementById('viewns_Z7_48CC1OC0O0VID0QCG60F962085_:printForm:captcha');
        if (!img) return null;
        var c = document.createElement('canvas');
        var ctx = c.getContext('2d');
        c.height = img.naturalHeight;
        c.width = img.naturalWidth;
        ctx.drawImage(img, 0, 0, img.naturalWidth, img.naturalHeight);
        return c.toDataURL();
    }";

            var base64string = await page.EvaluateAsync<string>(script);

            if (string.IsNullOrEmpty(base64string))
            {
                MessageBox.Show("Could not find the captcha image element on the page.", "Error");
                return string.Empty;
            }

            var base64 = base64string.Split(',').Last();
            var clientKey = "f35d396e27db69a278ead2739cb85e99";
            if (!string.IsNullOrEmpty(key))
                clientKey = key;

            var captcha = "";
            var api = new ImageToText
            {
                ClientKey = clientKey,
                BodyBase64 = base64
            };

            if (!api.CreateTask())
            {
                MessageBox.Show(api.ErrorMessage, "Error");
            }
            else if (!api.WaitForResult())
            {
                MessageBox.Show("Could not solve the captcha.", "Error");
            }
            else
            {
                captcha = api.GetTaskSolution().Text;
            }

            return captcha;
        }

        private async Task<string> GeneratePDFAsync(string downloadPath, string fileName)
        {
            // Create a HTML to PDF converter object with default settings
            HtmlToPdfConverter htmlToPdfConverter = new HtmlToPdfConverter();

            // Set license key received after purchase to use the converter in licensed mode
            htmlToPdfConverter.LicenseKey = "qiQ3JTc2JWdqZHdhMWRpaStnbH8lPDwlNjQrNDcrPDw8PA==";

            // Set an adddional delay in seconds to wait for JavaScript or AJAX calls after page load completed
            htmlToPdfConverter.ConversionDelay = 2;

            // Set a property to enable the conversion of URI links from HTML to PDF
            htmlToPdfConverter.PdfDocumentOptions.LiveUrlsEnabled = true;

            string outPdfFile = Path.Combine(downloadPath, fileName + ".pdf");

            try
            {
                // 1. Get the current page HTML using Playwright's asynchronous method
                string pageSource = await page.ContentAsync();

                HtmlDocument htmlDoc = new HtmlDocument();
                htmlDoc.LoadHtml(pageSource);

                var htmlBody = htmlDoc.DocumentNode.SelectSingleNode(@"//*[@id=""tcontent1""]");
                HtmlNode oldChild = htmlBody.ChildNodes[1];
                var date = DateTime.Today.ToShortDateString();

                HtmlNode dateNode = HtmlNode.CreateNode(@String.Format("<p style = \" font-family: 'Ubuntu', sans-serif; font-size: 12px; padding-top: 16px; padding-bottom: 2px; \"> {0}  </p>", date));
                htmlBody.InsertBefore(dateNode, oldChild);

                HtmlNode newChild = HtmlNode.CreateNode(@"<img src=""https://k2.karnataka.gov.in/wps/PA_TestResponse/img/layer_10.png"" id=""logo"" style=""width: 100px; height: 100px; padding-left: 315px; padding-bottom: 3px; align: right; display: block; "">");

                htmlBody.ReplaceChild(newChild, oldChild);

                HtmlNodeCollection children = new HtmlNodeCollection(htmlBody);

                HtmlNode h2Node = HtmlNode.CreateNode(@"<footer style=""float:right; padding-top: 16px;""><p style=""float:right; "">1/1</p></footer>");
                htmlBody.AppendChildren(children);

                children.Add(h2Node);

                htmlBody.AppendChildren(children);

                var htmlNodes = htmlDoc.GetElementbyId("printableRctDtl").InnerHtml;
                htmlToPdfConverter.HtmlViewerZoom = 110;
                htmlToPdfConverter.HtmlViewerWidth = 800;
                htmlToPdfConverter.PdfDocumentOptions.LeftMargin = 40;
                htmlToPdfConverter.PdfDocumentOptions.RightMargin = 40;

                var pdfobj = htmlToPdfConverter.ConvertHtml(htmlNodes, "");

                // Write the memory buffer in a PDF file
                File.WriteAllBytes(outPdfFile, pdfobj);

                string transactionNo;

                using (UglyToad.PdfPig.PdfDocument document = UglyToad.PdfPig.PdfDocument.Open(pdfobj))
                {
                    var pdfPage = document.GetPage(1);
                    string text = string.Join(" ", pdfPage.GetWords());
                    var pattern = string.Format(@"\b\w*" + "Transaction No." + @"\w*\s+\w+\b");
                    string match = Regex.Match(text, @pattern).Groups[0].Value;
                    string[] words = match.Split(' ');
                    transactionNo = words[words.Length - 1];
                }

                // Open the created PDF document in default PDF viewer
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(outPdfFile) { UseShellExecute = true });
                }
                catch
                {
                    // Ignore viewer exception if execution environment lacks a desktop shell
                }

                return transactionNo;
            }
            catch (Exception ex)
            {
                // The HTML to PDF conversion failed

                ErrorLogger.Log(ex, "Generate PDF");
                return "";
            }
        }

    }
}
