namespace Astrolabe.Core;

public static class Resolver
{
    public static ImmutableArray<Rule<RuleAction>> Resolve(
        IEnumerable<Member> members,
        ProblemList problems
    )
    {
        var rules = ImmutableArray.CreateBuilder<Rule<RuleAction>>();
        var definitions = new Definitions([], problems);
        var reducer = new Reducer(definitions);

        foreach (var member in members) {
            switch (member) {
                case Member.Definition def: {
                    var re = reducer.Reduce(def.Expr);
                    definitions.Define(def.Name.Value, def.Name.Loc, re);
                    break;
                }

                case Member.Rule rule: {
                    var re = reducer.Reduce(rule.Expr);
                    rules.Add(new Rule<RuleAction>(re, rule.Action));

                    if (re.MayBeEmpty) {
                        problems.Add(
                            new Problem(
                                "empty-rule",
                                "unexpected rule that may match the empty string; a rule that " +
                                    "may be empty will always match and get the lexer stuck",
                                rule.Loc
                            )
                        );
                    }

                    break;
                }
            }
        }

        return rules.DrainToImmutable();
    }
}
