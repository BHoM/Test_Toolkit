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
using BH.oM.Test.CodeCompliance.Attributes;
using BH.oM.Test.Results;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;
using System.Linq;
using System.Reflection;

namespace BH.Test.Engine.CodeCompliance
{
    public class CheckTests
    {
        /***************************************************/
        /**** Test Methods                              ****/
        /***************************************************/

        [Test]
        [Description("Checks that a plain Span takes its message and severity from the check's attributes, as before.")]
        public void PlainSpanUsesAttributes()
        {
            Error error = SingleError(nameof(ReturnsPlainSpan), out TestResult result);
            Assert.That(result.Status, Is.EqualTo(TestStatus.Error));
            Assert.That(error.Status, Is.EqualTo(TestStatus.Error));
            Assert.That(error.Message, Is.EqualTo("Attribute message"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a DescribedSpan with nothing set falls back to the check's attributes.")]
        public void EmptyDescribedSpanUsesAttributes()
        {
            Error error = SingleError(nameof(ReturnsEmptyDescribedSpan), out TestResult result);
            Assert.That(result.Status, Is.EqualTo(TestStatus.Error));
            Assert.That(error.Status, Is.EqualTo(TestStatus.Error));
            Assert.That(error.Message, Is.EqualTo("Attribute message"));
        }

        /***************************************************/

        [Test]
        [Description("Checks that a DescribedSpan's message and level replace the check's attributes for that result.")]
        public void DescribedSpanReplacesMessageAndLevel()
        {
            Error error = SingleError(nameof(ReturnsDescribedWarning), out TestResult result);
            Assert.That(result.Status, Is.EqualTo(TestStatus.Warning));
            Assert.That(error.Status, Is.EqualTo(TestStatus.Warning));
            Assert.That(error.Message, Is.EqualTo("Result message"));
        }

        /***************************************************/
        /**** Checks used by the tests                  ****/
        /***************************************************/

        [Message("Attribute message", "CheckTests")]
        [ErrorLevel(TestStatus.Error)]
        [ComplianceType(TestCheckType)]
        public static Span ReturnsPlainSpan(AttributeSyntax node)
        {
            return new Span { Start = node.Span.Start, Length = node.Span.Length };
        }

        /***************************************************/

        [Message("Attribute message", "CheckTests")]
        [ErrorLevel(TestStatus.Error)]
        [ComplianceType(TestCheckType)]
        public static Span ReturnsEmptyDescribedSpan(AttributeSyntax node)
        {
            return new DescribedSpan { Start = node.Span.Start, Length = node.Span.Length };
        }

        /***************************************************/

        [Message("Attribute message", "CheckTests")]
        [ErrorLevel(TestStatus.Error)]
        [ComplianceType(TestCheckType)]
        public static Span ReturnsDescribedWarning(AttributeSyntax node)
        {
            return new DescribedSpan { Start = node.Span.Start, Length = node.Span.Length, Message = "Result message", Level = TestStatus.Warning };
        }

        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static Error SingleError(string checkName, out TestResult result)
        {
            MethodInfo check = typeof(CheckTests).GetMethod(checkName);
            AttributeSyntax attribute = CSharpSyntaxTree.ParseText("[Example]\npublic enum Example { A }").GetRoot().DescendantNodes().OfType<AttributeSyntax>().Single();
            result = BH.Engine.Test.CodeCompliance.Compute.Check(check, attribute, TestCheckType);
            return result.Information.OfType<Error>().Single();
        }

        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private const string TestCheckType = "unit-test";

        /***************************************************/
    }
}
