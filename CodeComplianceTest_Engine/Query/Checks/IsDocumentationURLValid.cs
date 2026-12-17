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

using BH.oM.Test.CodeCompliance;
using BH.oM.Test.CodeCompliance.Attributes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BH.oM.Test;

using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace BH.Engine.Test.CodeCompliance.Checks
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Checks that the URL in a DocumentationURL attribute can be reached.\n" +
            "Fails if the link is known to be wrong: 404 or 410, a host name that does not exist, or a URL that is not http or https.\n" +
            "Reports a warning if the link could not be verified, for example because the site refused the request, returned another error or did not answer in time.")]
        [Message("Documentation link does not link to a valid web resource", "IsDocumentationURLValid")]
        [ErrorLevel(TestStatus.Error)]
        [Path(@"([a-zA-Z0-9]+)_(oM|Engine|Adapter)\\.*\.cs$")]
        [Path(@"([a-zA-Z0-9]+)_Engine\\Objects\\.*\.cs$", false)]
        [Path(@"([a-zA-Z0-9]+)_Tests\\.*\.cs$", false)]     //NUnit style projects
        [Path(@"([a-zA-Z0-9]+)_Test\\.*\.cs$", false)]      //Verification projects
        [ComplianceType("documentation")]
        public static Span IsDocumentationURLValid(this AttributeSyntax node)
        {
            if (node == null)
                return null;

            if (node.Name.ToString() != "DocumentationURL")
                return null;

            var url = node.ArgumentList.Arguments[0].ToString().Replace("\"", "");

            DescribedSpan result = UrlResult(url);
            if (result == null)
                return null;

            result.Start = node.Span.Start;
            result.Length = node.Span.Length;
            return result;
        }

        /***************************************************/
        /**** Internal Methods                          ****/
        /***************************************************/

        //Fail only when the response shows the link is wrong. Anything else, including a site refusing automated requests, could not be verified and is a warning
        internal static DescribedSpan UrlResult(HttpStatusCode statusCode, string reasonPhrase)
        {
            int code = (int)statusCode;
            if (code >= 200 && code <= 299)
                return null;

            string status = $"{code} {reasonPhrase}".TrimEnd();

            if (statusCode == HttpStatusCode.NotFound || statusCode == HttpStatusCode.Gone)
                return Dead($"the server returned {status}");

            if (code == 401 || code == 403 || code == 429 || code == 451)
                return Unverified($"the site refused the request ({status})");

            return Unverified($"the site returned {status}");
        }

        /***************************************************/

        internal static DescribedSpan UrlResult(Exception exception, TimeSpan timeout)
        {
            if (exception is TaskCanceledException)
                return Unverified($"the site did not answer within {timeout.TotalSeconds} seconds");

            Exception cause = exception.InnerException ?? exception;

            //Only a failed request means the link could not be verified. Any other fault still fails the check, as it always has
            if (!(exception is HttpRequestException))
                return Dead($"the request could not be made ({cause.GetType().Name}: {cause.Message})");

            for (Exception inner = exception; inner != null; inner = inner.InnerException)
            {
                SocketException socketException = inner as SocketException;
                if (socketException != null && socketException.SocketErrorCode == SocketError.HostNotFound)
                    return Dead("the host name could not be found");
            }

            return Unverified($"the request failed ({cause.GetType().Name}: {cause.Message})");
        }

        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static DescribedSpan UrlResult(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return Dead("it is not an absolute http or https URL");

            try
            {
                using (HttpResponseMessage response = m_UrlClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult())
                {
                    return UrlResult(response.StatusCode, response.ReasonPhrase);
                }
            }
            catch (Exception e)
            {
                return UrlResult(e, m_UrlClient.Timeout);
            }
        }

        /***************************************************/

        private static DescribedSpan Dead(string reason)
        {
            return new DescribedSpan { Message = $"Documentation link does not link to a valid web resource: {reason}", Level = TestStatus.Error };
        }

        /***************************************************/

        private static DescribedSpan Unverified(string reason)
        {
            return new DescribedSpan { Message = $"Documentation link could not be verified: {reason}. Check it in a browser", Level = TestStatus.Warning };
        }

        /***************************************************/

        private static HttpClient CreateUrlClient()
        {
            //Some sites refuse requests that carry no User-Agent, so identify the check and where to read about it
            HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "BHoM-ComplianceCheck/1.0 (+https://bhom.xyz/documentation/DevOps/Code%20Compliance%20and%20CI/Compliance%20Checks/IsDocumentationURLValid/)");
            //A single client lives as long as the host process, so do not keep connections, and their DNS results, open between checks
            client.DefaultRequestHeaders.ConnectionClose = true;
            return client;
        }

        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private static readonly HttpClient m_UrlClient = CreateUrlClient();

        /***************************************************/
    }
}



