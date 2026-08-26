using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace FrankingPay.Core.Selenium
{
    public class Base
    {
        protected static void WaitForReady(IWebDriver webDriver)
        {
            TimeSpan timeSpan = TimeSpan.FromSeconds(120);
            WebDriverWait wait = new WebDriverWait(webDriver, timeSpan);
            wait.Until(driver => {
                bool isAjaxFinished = (bool)((IJavaScriptExecutor)driver).
                    ExecuteScript("return jQuery.active == 0");
                try
                {
                    var loader = driver.FindElement(By.ClassName("loader-mask")).GetAttribute("style");
                    Console.WriteLine(loader);
                    return loader.Split(':')[1] == " none;";
                }
                catch
                {
                    return isAjaxFinished;
                }
            });
        }

        protected static void WaitForSelectionReady(IWebDriver webDriver,string elemID)
        {
            TimeSpan timeSpan = TimeSpan.FromSeconds(60);
            WebDriverWait wait = new WebDriverWait(webDriver, timeSpan);
            wait.Until(driver => {
               
                try
                {
                    var selectElm = webDriver.FindElement(By.Id(elemID));
                    var ddl = new SelectElement(selectElm);
                    var optCnt = ddl.Options.Count;
                    return optCnt > 1;
                }
                catch
                {
                    return false;
                }
            });
        }

        protected static void WaitForElementReady(IWebDriver webDriver, string elemID)
        {
            TimeSpan timeSpan = TimeSpan.FromSeconds(90);
            WebDriverWait wait = new WebDriverWait(webDriver, timeSpan);
            wait.Until(driver => {

                try
                {
                    var selectElm = webDriver.FindElement(By.Id(elemID));
                    return selectElm != null;
                }
                catch
                {
                    return false;
                }
            });
        }

        protected static void WaitFor(IWebDriver webDriver, int inSeconds = 0)
        {
            Thread.Sleep(inSeconds * 1000);
        }

        private static string ResolveChromeDriverDirectory()
        {
            const string driverExe = "chromedriver.exe";
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string execDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

            string[] candidates = new[]
            {
                baseDir,
                execDir,
                Path.Combine(baseDir, "..", "packages", "Selenium.WebDriver.ChromeDriver.148.0.7778.9700", "driver", "win32"),
                Path.Combine(baseDir, "..", "FrankingPay.UI")
            };

            foreach (var candidate in candidates)
            {
                if (string.IsNullOrWhiteSpace(candidate))
                {
                    continue;
                }

                try
                {
                    string candidateDir = Path.GetFullPath(candidate);
                    if (Directory.Exists(candidateDir) && File.Exists(Path.Combine(candidateDir, driverExe)))
                    {
                        return candidateDir;
                    }
                }
                catch
                {
                    // Skip invalid paths
                    continue;
                }
            }

            try
            {
                foreach (var file in Directory.EnumerateFiles(baseDir, driverExe, SearchOption.AllDirectories))
                {
                    return Path.GetDirectoryName(file);
                }
            }
            catch
            {
                // Ignore search failures
            }

            // For ClickOnce deployments or when chromedriver is in PATH, return null to let ChromeDriverService find it
            return null;
        }

        protected static IWebDriver GetChromeDriver()
        {
            const string driverExe = "chromedriver.exe";
            string driverDirectory = ResolveChromeDriverDirectory();
            string driverFullPath = driverDirectory != null ? Path.Combine(driverDirectory, driverExe) : driverExe;

            ChromeOptions options = new ChromeOptions();
            options.AddArgument("--no-sandbox");
            options.AddArgument("--disable-infobars");
            options.AddArgument("--disable-dev-shm-usage");
            options.AddArgument("--start-maximized");
            options.AddArgument("--disable-gpu");

            try
            {
                ChromeDriverService service;
                if (driverDirectory != null)
                {
                    service = ChromeDriverService.CreateDefaultService(driverDirectory);
                }
                else
                {
                    // For ClickOnce deployments or when chromedriver is in PATH
                    service = ChromeDriverService.CreateDefaultService();
                }

                service.HideCommandPromptWindow = true;

                return new ChromeDriver(service, options);
            }
            catch (Exception ex)
            {
                string message = $"ChromeDriver initialization failed. Tried driver path: '{driverFullPath}'. BaseDirectory: '{AppDomain.CurrentDomain.BaseDirectory}'. ExecutingAssembly: '{Assembly.GetExecutingAssembly().Location}'.";
                Trace.TraceError(message);
                Trace.TraceError(ex.ToString());
                throw new InvalidOperationException(message, ex);
            }
        }
    }
}
