using System.Text.RegularExpressions;

namespace LoginSystem.Services;

public static class PasswordPolicy
{
    public static List<string> Check(string? p)
    {
        var problems = new List<string>();
        p ??= "";

        if (p.Length < 8) problems.Add("at least 8 characters");
        if (Regex.Matches(p, "[A-Za-z]").Count < 4) problems.Add("at least 4 letters");
        if (!Regex.IsMatch(p, "[A-Z]")) problems.Add("an uppercase letter");
        if (!Regex.IsMatch(p, "[a-z]")) problems.Add("a lowercase letter");
        if (!Regex.IsMatch(p, "[0-9]")) problems.Add("a number");
        if (!Regex.IsMatch(p, @"[^A-Za-z0-9\s]")) problems.Add("a special character");

        return problems;
    }
}