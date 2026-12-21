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
using System.ComponentModel;

namespace BH.oM.Test.CodeCompliance
{
    [Description("A Span returned by a compliance check that can also carry its own message and severity. When set, they replace the check's Message and ErrorLevel attributes for this result only.")]
    public class DescribedSpan : Span
    {
        [Description("Message for this result. When empty, the check's Message attribute is used.")]
        public virtual string Message { get; set; } = "";

        [Description("Severity for this result. When not set, the check's ErrorLevel attribute is used.")]
        public virtual TestStatus? Level { get; set; } = null;
    }
}
