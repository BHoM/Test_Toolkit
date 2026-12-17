/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2027, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *                                           
 *                                                                              
 * The BHoM is free software: you can redistribute it and/or modify         
 * it under the terms of the GNU Lesser General Public License as published by  
 * the Free Software Foundation, either version 3.0 of the License, or          
 * (at your option) any later version.                                          
 *                                                                              
 * The BHoM is distributed in the hope that it will be useful,              
 * but WITHOUT ANY WARRANTY; without even the implied warranty of               
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the                 
 * GNU Lesser General Public License for more details.                          
 *                                                                            
 * You should have received a copy of the GNU Lesser General Public License     
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.      
 */

using BH.oM.Test;
using BH.oM.Test.CodeCompliance;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading.Tasks;

namespace BH.Test.Engine.CodeCompliance
{
    public class IsDocumentationURLValidTests
    {
        /***************************************************/
        /**** Setup                                     ****/
        /***************************************************/

        [OneTimeSetUp]
        [Description("Starts a local HTTP listener on a free port, so that the tests do not depend on any external website.")]
        public void StartServer()
        {
            TcpListener portFinder = new TcpListener(IPAddress.Loopback, 0);
            portFinder.Start();
            int port = ((IPEndPoint)portFinder.LocalEndpoint).Port;
            portFinder.Stop();

            m_BaseUrl = $"http://localhost:{port}/";
            m_Server = new HttpListener();
            m_Server.Prefixes.Add(m_BaseUrl);
            m_Server.Start();
            m_ServerLoop = Task.Run(Serve);
        }

        /***************************************************/

        [OneTimeTearDown]
        [Description("Stops the local HTTP listener and waits up to five seconds for its request loop to finish.")]
        public void StopServer()
        {
            //Guarded so that a failure in StartServer is reported rather than hidden behind a NullReferenceException here
            if (m_Server?.IsListening == true)
                m_Server.Stop();

            m_Server?.Close();
            m_ServerLoop?.Wait(TimeSpan.FromSeconds(5));
        }

        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [Test]
        [Description("Checks that a URL returning 200 OK passes.")]
        public void OkResponsePasses()
        {
            Assert.That(Check(m_BaseUrl + "ok"), Is.Null);
        }

        /***************************************************/

        [Test]
        [Description("Checks that any successful response passes, using 204 No Content, rather than only 200 OK.")]
        public void NoContentResponsePasses()
        {
            Assert.That(Check(m_BaseUrl + "nocontent"), Is.Null);
        }

        /***************************************************/

        [Test]
        [Description("Checks that a URL returning 404 Not Found is reported as a failure.")]
        public void NotFoundResponseFails()
        {
            Assert.That(Check(m_BaseUrl + "missing"), Is.Not.Null);
        }

        /***************************************************/

        [Test]
        [Description("Checks that a site which refuses requests carrying no User-Agent passes, because the check sends one.")]
        public void SiteRejectingRequestsWithoutUserAgentPasses()
        {
            Assert.That(Check(m_BaseUrl + "needs-user-agent"), Is.Null);
        }

        /***************************************************/

        [Test]
        [Description("Checks that the User-Agent sent by the check identifies it as the BHoM compliance check.")]
        public void UserAgentIdentifiesTheCheck()
        {
            m_LastUserAgent = null;
            Check(m_BaseUrl + "needs-user-agent");
            Assert.That(m_LastUserAgent, Does.StartWith("BHoM-ComplianceCheck/"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a URL with a scheme other than HTTP or HTTPS is reported as a failure rather than throwing an exception.")]
        public void NonHttpSchemeFailsWithoutThrowing()
        {
            Span result = null;
            Assert.That(() => result = Check("ftp://example.com/"), Throws.Nothing);
            Assert.That(result, Is.Not.Null);
        }

        /***************************************************/

        //Relies on the .invalid top-level domain never resolving (RFC 6761). Behind an HTTP proxy the proxy's own error, such as a 502, still fails the check, so this passes for a different reason. A DNS resolver that answers for .invalid can make it fail.
        [Test]
        [Description("Checks that a URL whose host cannot be resolved is reported as a failure rather than throwing an exception.")]
        public void UnresolvableHostFailsWithoutThrowing()
        {
            Span result = null;
            Assert.That(() => result = Check("http://example.invalid/"), Throws.Nothing);
            Assert.That(result, Is.Not.Null);
        }

        [TestCase("gone", 410)]
        [TestCase("redirect-missing", 404)]
        [Description("Checks that a page the server reports as missing or gone, including at the end of a redirect, fails and gives the status in the message.")]
        public void MissingPageFailsWithStatus(string path, int status)
        {
            DescribedSpan result = Check(m_BaseUrl + path) as DescribedSpan;
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Level, Is.EqualTo(TestStatus.Error));
            Assert.That(result.Message, Does.StartWith("Documentation link does not link to a valid web resource").And.Contain(status.ToString()));
        }

        /***************************************************/

        [TestCase("unauthorized", 401)]
        [TestCase("forbidden", 403)]
        [TestCase("too-many-requests", 429)]
        [Description("Checks that a site refusing the request is reported as a warning that says it refused, not as a dead link.")]
        public void RefusedRequestIsAWarning(string path, int status)
        {
            DescribedSpan result = Check(m_BaseUrl + path) as DescribedSpan;
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Level, Is.EqualTo(TestStatus.Warning));
            Assert.That(result.Message, Does.StartWith("Documentation link could not be verified: the site refused the request").And.Contain(status.ToString()));
        }

        /***************************************************/

        [TestCase("bad-request", 400)]
        [TestCase("server-error", 500)]
        [TestCase("unavailable", 503)]
        [Description("Checks that any other error status is reported as a warning that gives the status.")]
        public void OtherErrorStatusIsAWarning(string path, int status)
        {
            DescribedSpan result = Check(m_BaseUrl + path) as DescribedSpan;
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Level, Is.EqualTo(TestStatus.Warning));
            Assert.That(result.Message, Does.StartWith("Documentation link could not be verified: the site returned").And.Contain(status.ToString()));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a redirect ending on a successful page passes.")]
        public void RedirectToOkPasses()
        {
            Assert.That(Check(m_BaseUrl + "redirect-ok"), Is.Null);
        }

        /***************************************************/

        [Test]
        [Description("Checks that a redirect loop is reported as a warning, because the link could not be verified.")]
        public void RedirectLoopIsAWarning()
        {
            DescribedSpan result = Check(m_BaseUrl + "redirect-loop") as DescribedSpan;
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Level, Is.EqualTo(TestStatus.Warning));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a URL with a scheme other than HTTP or HTTPS fails as a dead link and says why.")]
        public void NonHttpSchemeFailsWithReason()
        {
            DescribedSpan result = Check("ftp://example.com/") as DescribedSpan;
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Level, Is.EqualTo(TestStatus.Error));
            Assert.That(result.Message, Does.Contain("not an absolute http or https URL"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a request failing because the host name does not exist fails as a dead link, without needing a network.")]
        public void HostNotFoundFails()
        {
            Exception exception = new HttpRequestException("No such host is known.", new SocketException((int)SocketError.HostNotFound));
            DescribedSpan result = BH.Engine.Test.CodeCompliance.Query.DocumentationURLExceptionResult(exception, TimeSpan.FromSeconds(30));
            Assert.That(result.Level, Is.EqualTo(TestStatus.Error));
            Assert.That(result.Message, Does.Contain("host name could not be found"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a temporary name resolution failure is a warning, because the host may exist.")]
        public void TemporaryDnsFailureIsAWarning()
        {
            Exception exception = new HttpRequestException("This is usually a temporary error.", new SocketException((int)SocketError.TryAgain));
            DescribedSpan result = BH.Engine.Test.CodeCompliance.Query.DocumentationURLExceptionResult(exception, TimeSpan.FromSeconds(30));
            Assert.That(result.Level, Is.EqualTo(TestStatus.Warning));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a timeout is a warning that gives the time allowed.")]
        public void TimeoutIsAWarning()
        {
            DescribedSpan result = BH.Engine.Test.CodeCompliance.Query.DocumentationURLExceptionResult(new TaskCanceledException(), TimeSpan.FromSeconds(30));
            Assert.That(result.Level, Is.EqualTo(TestStatus.Warning));
            Assert.That(result.Message, Does.Contain("did not answer within 30 seconds"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a TLS failure is a warning that names the cause.")]
        public void TlsFailureIsAWarning()
        {
            Exception exception = new HttpRequestException("The SSL connection could not be established.", new AuthenticationException("The remote certificate is invalid."));
            DescribedSpan result = BH.Engine.Test.CodeCompliance.Query.DocumentationURLExceptionResult(exception, TimeSpan.FromSeconds(30));
            Assert.That(result.Level, Is.EqualTo(TestStatus.Warning));
            Assert.That(result.Message, Does.Contain("AuthenticationException"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a fault other than a failed request still fails the check, as it did before warnings were introduced.")]
        public void UnexpectedExceptionFails()
        {
            DescribedSpan result = BH.Engine.Test.CodeCompliance.Query.DocumentationURLExceptionResult(new InvalidOperationException("Unexpected."), TimeSpan.FromSeconds(30));
            Assert.That(result.Level, Is.EqualTo(TestStatus.Error));
            Assert.That(result.Message, Does.Contain("InvalidOperationException"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a proxy refusing the request is a warning that gives the status, without saying the site refused it.")]
        public void ProxyAuthenticationIsAWarning()
        {
            DescribedSpan result = BH.Engine.Test.CodeCompliance.Query.DocumentationURLStatusResult(HttpStatusCode.ProxyAuthenticationRequired, "Proxy Authentication Required");
            Assert.That(result.Level, Is.EqualTo(TestStatus.Warning));
            Assert.That(result.Message, Does.Contain("the site returned 407").And.Not.Contain("refused"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a success status gives no result.")]
        public void SuccessStatusGivesNoResult()
        {
            Assert.That(BH.Engine.Test.CodeCompliance.Query.DocumentationURLStatusResult(HttpStatusCode.OK, "OK"), Is.Null);
        }

        /***************************************************/
        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static Span Check(string url)
        {
            string source = $"[DocumentationURL(\"{url}\", DocumentationType.Documentation)]\npublic enum Example {{ A }}";
            AttributeSyntax attribute = CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<AttributeSyntax>().Single();
            return BH.Engine.Test.CodeCompliance.Checks.Query.IsDocumentationURLValid(attribute);
        }

        /***************************************************/

        private void Serve()
        {
            while (m_Server.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = m_Server.GetContext();
                }
                catch (Exception e) when (e is HttpListenerException || e is ObjectDisposedException)
                {
                    return; //Listener stopped by StopServer
                }

                string userAgent = context.Request.UserAgent;
                switch (context.Request.Url.AbsolutePath)
                {
                    case "/ok":
                        context.Response.StatusCode = 200;
                        break;
                    case "/nocontent":
                        context.Response.StatusCode = 204;
                        break;
                    case "/needs-user-agent":
                        m_LastUserAgent = userAgent;
                        context.Response.StatusCode = string.IsNullOrEmpty(userAgent) ? 403 : 200;
                        break;
                    case "/gone":
                        context.Response.StatusCode = 410;
                        break;
                    case "/unauthorized":
                        context.Response.StatusCode = 401;
                        break;
                    case "/forbidden":
                        context.Response.StatusCode = 403;
                        break;
                    case "/too-many-requests":
                        context.Response.StatusCode = 429;
                        break;
                    case "/bad-request":
                        context.Response.StatusCode = 400;
                        break;
                    case "/server-error":
                        context.Response.StatusCode = 500;
                        break;
                    case "/unavailable":
                        context.Response.StatusCode = 503;
                        break;
                    case "/redirect-ok":
                        context.Response.Redirect(m_BaseUrl + "ok");
                        break;
                    case "/redirect-missing":
                        context.Response.Redirect(m_BaseUrl + "missing");
                        break;
                    case "/redirect-loop":
                        context.Response.Redirect(m_BaseUrl + "redirect-loop");
                        break;
                    default:
                        context.Response.StatusCode = 404;
                        break;
                }
                context.Response.Close();
            }
        }

        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private HttpListener m_Server;
        private Task m_ServerLoop;
        private string m_BaseUrl;
        private string m_LastUserAgent;

        /***************************************************/
    }
}

