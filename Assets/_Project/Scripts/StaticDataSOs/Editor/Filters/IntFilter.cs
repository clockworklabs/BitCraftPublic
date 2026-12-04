using System;
using System.Text.RegularExpressions;

namespace BitCraft.StaticData
{
    public class IntFilter : StaticDataFilter<int>
    {
        protected override string[] Hints => new[]
        {
            "Use 'x=100' to match 100 exactly.", "Use 'x<=100' to check if it's less or equal than 100",
            "Same goes for '<' '>' '<=' '>=' but x has to be on the left.",
            "Use 'x>10 x<90 to check multiple conditions.",
            "Typing '100' will return any number that has 100 in it, like '20100'."
        };

        public override bool IsMatch(int obj, string searchTerm)
        {
            var eval = Evaluate(searchTerm, obj);
            if (eval == null)
            {
                return obj.ToString().Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
            }

            return eval.Value;
        }

        public static bool? Evaluate(string expression, int x)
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

        private static bool? EvaluateSingleExpression(string expression, int x)
        {
            // Define a regular expression pattern to match the operators and the comparison value
            string pattern = @"^(?<variable>[a-zA-Z]+)(?<operator>[<>]=?|=)(?<value>\d+)$";

            // Match the expression against the pattern
            Match match = Regex.Match(expression, pattern);

            // If the expression matches the pattern
            if (match.Success)
            {
                // Extract variable, operator, and value
                string variable = match.Groups["variable"].Value;
                string op = match.Groups["operator"].Value;
                int value = int.Parse(match.Groups["value"].Value);

                // Evaluate the expression based on the operator
                switch (op)
                {
                    case ">": return x > value;
                    case "<": return x < value;
                    case ">=": return x >= value;
                    case "<=": return x <= value;
                    case "=": return x == value;
                    default: return null;
                }
            }

            return null;
        }
    }
}