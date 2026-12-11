using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace FluentEndpoints.Validation;

/// <summary>Rules for strings.</summary>
public static class StringRules
{
    extension<T>(IRuleBuilder<T, string> rule)
    {
        /// <summary>Fails unless the string matches <paramref name="regex"/>.</summary>
        /// <remarks>A match that times out fails the rule and ends the validation call.</remarks>
        public IRuleOptions<T, string> Matches(Regex regex)
        {
            ArgumentNullException.ThrowIfNull(regex);
            return rule.Must((value, context) =>
                {
                    try
                    {
                        return regex.IsMatch(value);
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        context.State.StopAfterNextError();
                        return false;
                    }
                })
                .WithDefaultMessage("'{PropertyName}' is not in the correct format.")
                .WithDefaultErrorCode()
                .WithMetadata(new PatternMetadata(regex.ToString()));
        }

        /// <summary>Fails unless the string matches <paramref name="pattern"/>.</summary>
        /// <remarks>A match that times out after two seconds fails the rule and ends the validation call.</remarks>
        public IRuleOptions<T, string> Matches([StringSyntax(StringSyntaxAttribute.Regex)] string pattern) =>
            rule.Matches(pattern, RegexOptions.None);

        /// <summary>Fails unless the string matches <paramref name="pattern"/>.</summary>
        /// <remarks>A match that times out after two seconds fails the rule and ends the validation call.</remarks>
        public IRuleOptions<T, string> Matches(
            [StringSyntax(StringSyntaxAttribute.Regex, nameof(options))] string pattern,
            RegexOptions options)
        {
            ArgumentNullException.ThrowIfNull(pattern);
            return rule.Matches(new Regex(pattern, options, TimeSpan.FromSeconds(2)));
        }

        /// <summary>
        /// Fails unless the string has one <c>@</c>, which is neither its first nor its last character.
        /// </summary>
        public IRuleOptions<T, string> EmailAddress() =>
            rule.Must(static value =>
                {
                    var at = value.IndexOf('@');
                    return at > 0 && at < value.Length - 1 && at == value.LastIndexOf('@');
                })
                .WithDefaultMessage("'{PropertyName}' is not a valid email address.")
                .WithDefaultErrorCode()
                .WithMetadata(new FormatMetadata("email"));
    }
}
