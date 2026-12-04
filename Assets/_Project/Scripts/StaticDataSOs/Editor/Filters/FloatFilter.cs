using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class FloatFilter : StaticDataFilter<float>
    {
        protected override string[] Hints => new[]
        {
            "Use 'x=100' to match 100 exactly.", "Use 'x<=100' to check if it's less or equal than 100",
            "Same goes for '<' '>' '<=' '>=' but x has to be on the left.",
            "Use 'x>10 x<90 to check multiple conditions.",
            "Typing '100' will return any number that has 100 in it, like '20100'."
        };

        public override bool IsMatch(float obj, string searchTerm)
        {
            var eval = EvaluateExpression(searchTerm, obj);
            if (eval == null)
            {
                return obj.ToString(CultureInfo.InvariantCulture).Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase);
            }

            return eval.Value;
        }

        public static bool? EvaluateExpression(string expression, float x)
        {
            var tokens = expression.Split(" ");
            foreach (var t in tokens)
            {
                var result = EvaluateSingleExpression(t, x);
                switch (result)
                {
                    case null:
                        return null;
                    case false:
                        return false;
                }
            }

            return true;
        }

        private static bool? EvaluateSingleExpression(string expression, float x)
        {
            // Define a regular expression pattern to match the operators and the comparison value
            string pattern = @"^(?<variable>[a-zA-Z]+)(?<operator>[<>]=?|=)(?<value>[-+]?\d*\.?\d+)$";

            // Match the expression against the pattern
            Match match = Regex.Match(expression, pattern);

            // If the expression matches the pattern
            if (match.Success)
            {
                // Extract variable, operator, and value
                string variable = match.Groups["variable"].Value;
                string op = match.Groups["operator"].Value;
                float value = Convert.ToSingle(match.Groups["value"].Value, CultureInfo.InvariantCulture.NumberFormat);

                // Evaluate the expression based on the operator
                switch (op)
                {
                    case ">": return x > value;
                    case "<": return x < value;
                    case ">=": return x >= value;
                    case "<=": return x <= value;
                    case "=": return Mathf.Approximately(x, value);
                    default: return null;
                }
            }

            return null;
        }
    }
}