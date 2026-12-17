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

using BH.oM.Base.Attributes;
using BH.oM.Test;
using BH.oM.Test.CodeCompliance;
using System.ComponentModel;
using System.Net;

namespace BH.Engine.Test.CodeCompliance
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Classifies the HTTP status returned for a DocumentationURL. 404 and 410 mean the link is wrong and give an error. Any other unsuccessful status means the link could not be verified and gives a warning.")]
        [Input("statusCode", "The HTTP status code returned for the URL.")]
        [Input("reasonPhrase", "The reason phrase returned with the status code, used in the message.")]
        [Output("result", "A DescribedSpan with the message and level for the result, without a position, or null if the status is a success.")]
        public static DescribedSpan DocumentationURLStatusResult(this HttpStatusCode statusCode, string reasonPhrase = "")
        {
            int code = (int)statusCode;
            if (code >= 200 && code <= 299)
                return null;

            string status = $"{code} {reasonPhrase}".TrimEnd();

            if (statusCode == HttpStatusCode.NotFound || statusCode == HttpStatusCode.Gone)
                return DeadDocumentationURL($"the server returned {status}");

            if (code == 401 || code == 403 || code == 429 || code == 451)
                return UnverifiedDocumentationURL($"the site refused the request ({status})");

            return UnverifiedDocumentationURL($"the site returned {status}");
        }

        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static DescribedSpan DeadDocumentationURL(string reason)
        {
            return new DescribedSpan { Message = $"Documentation link does not link to a valid web resource: {reason}", Level = TestStatus.Error };
        }

        /***************************************************/

        private static DescribedSpan UnverifiedDocumentationURL(string reason)
        {
            return new DescribedSpan { Message = $"Documentation link could not be verified: {reason}. Check it in a browser", Level = TestStatus.Warning };
        }

        /***************************************************/
    }
}
