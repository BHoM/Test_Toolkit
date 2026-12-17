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
using BH.oM.Test.CodeCompliance;
using System;
using System.ComponentModel;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace BH.Engine.Test.CodeCompliance
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Classifies an exception thrown while requesting a DocumentationURL. A host name that does not exist, or any exception other than a failed request or a timeout, gives an error. A timeout or any other failed request means the link could not be verified and gives a warning.")]
        [Input("exception", "The exception thrown by the request.")]
        [Input("timeout", "The time allowed for the request, used in the message for a timeout.")]
        [Output("result", "A DescribedSpan with the message and level for the result, without a position.")]
        public static DescribedSpan DocumentationURLExceptionResult(this Exception exception, TimeSpan timeout)
        {
            if (exception == null)
                return null;

            if (exception is TaskCanceledException)
                return UnverifiedDocumentationURL($"the site did not answer within {timeout.TotalSeconds} seconds");

            Exception cause = exception.InnerException ?? exception;

            //Only a failed request means the link could not be verified. Any other fault still fails the check, as it always has
            if (!(exception is HttpRequestException))
                return DeadDocumentationURL($"the request could not be made ({cause.GetType().Name}: {cause.Message})");

            for (Exception inner = exception; inner != null; inner = inner.InnerException)
            {
                SocketException socketException = inner as SocketException;
                if (socketException != null && socketException.SocketErrorCode == SocketError.HostNotFound)
                    return DeadDocumentationURL("the host name could not be found");
            }

            return UnverifiedDocumentationURL($"the request failed ({cause.GetType().Name}: {cause.Message})");
        }

        /***************************************************/
    }
}
