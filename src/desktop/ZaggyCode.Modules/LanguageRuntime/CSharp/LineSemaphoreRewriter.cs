namespace ZaggyCode.Modules.LanguageRuntime.CSharp;

//#:NO_AI
public class LineSemaphoreRewriter(CSharpSettings settings, string semaphoreAccessExpression) : CSharpSyntaxRewriter
{
    private readonly bool _useTopLevelStatements = settings.UseTopLevelStatements;
    private readonly string _semaphoreAccessExpression = semaphoreAccessExpression;

    // Барьер, который сообщает движку номер строки и ждёт темпа.
    private StatementSyntax CreateWaitStatement(int line)
    {
        InvocationExpressionSyntax waitInvocation = SyntaxFactory.InvocationExpression(
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                SyntaxFactory.ParseExpression(_semaphoreAccessExpression),
                SyntaxFactory.IdentifierName("Wait")
            ),
            SyntaxFactory.ArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument(
                        SyntaxFactory.LiteralExpression(
                            SyntaxKind.NumericLiteralExpression,
                            SyntaxFactory.Literal(line)
                        )
                    )
                )
            )
        );

        return SyntaxFactory.ExpressionStatement(waitInvocation);
    }

    private StatementSyntax CreateWaitStatement(SyntaxNode node)
        => CreateWaitStatement(GetSourceLine(node));

    private static int GetSourceLine(SyntaxNode node)
        => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

    // Обработка для Top-level statements
    public override SyntaxNode? VisitCompilationUnit(CompilationUnitSyntax node)
    {
        if (_useTopLevelStatements)
        {
            SyntaxList<MemberDeclarationSyntax> newGlobalMembers = SyntaxFactory.List<MemberDeclarationSyntax>();

            foreach (MemberDeclarationSyntax member in node.Members)
            {
                // Проверяем глобальные стейтменты (выражения, объявления и т.д.)
                if (member is GlobalStatementSyntax globalStatement)
                {
                    StatementSyntax waitStatement = CreateWaitStatement(globalStatement);
                    newGlobalMembers = newGlobalMembers.Add(SyntaxFactory.GlobalStatement(waitStatement));
                }

                // Добавляем оригинальный член
                newGlobalMembers = newGlobalMembers.Add((MemberDeclarationSyntax)Visit(member));
            }

            return node.WithMembers(newGlobalMembers);
        }

        return base.VisitCompilationUnit(node);
    }

    // Внутри блоков каждый оператор получает собственный шаг темпа.
    public override SyntaxNode? VisitBlock(BlockSyntax node)
    {
        SyntaxList<StatementSyntax> newStatements = SyntaxFactory.List<StatementSyntax>();

        foreach (StatementSyntax statement in node.Statements)
        {
            if (statement is not EmptyStatementSyntax)
            {
                newStatements = newStatements.Add(CreateWaitStatement(statement));
            }

            newStatements = newStatements.Add((StatementSyntax)Visit(statement));
        }

        return node.WithStatements(newStatements);
    }

    // Секции switch обходятся отдельно: это не блоки.
    public override SyntaxNode? VisitSwitchSection(SwitchSectionSyntax node)
    {
        SyntaxList<StatementSyntax> newStatements = SyntaxFactory.List<StatementSyntax>();

        foreach (StatementSyntax statement in node.Statements)
        {
            newStatements = newStatements.Add(CreateWaitStatement(statement));
            newStatements = newStatements.Add((StatementSyntax)Visit(statement));
        }

        return node.WithStatements(newStatements);
    }

    public override SyntaxNode? VisitWhileStatement(WhileStatementSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    public override SyntaxNode? VisitDoStatement(DoStatementSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    public override SyntaxNode? VisitForStatement(ForStatementSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    public override SyntaxNode? VisitForEachStatement(ForEachStatementSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    public override SyntaxNode? VisitLockStatement(LockStatementSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    public override SyntaxNode? VisitFixedStatement(FixedStatementSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    public override SyntaxNode? VisitUsingStatement(UsingStatementSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    public override SyntaxNode? VisitIfStatement(IfStatementSyntax node)
    {
        IfStatementSyntax result = node.WithStatement(WrapStatement(node.Statement));

        if (node.Else is not null)
            result = result.WithElse((ElseClauseSyntax)VisitElseClause(node.Else)!);

        return result;
    }

    public override SyntaxNode? VisitElseClause(ElseClauseSyntax node)
        => node.WithStatement(WrapStatement(node.Statement));

    // Ветвь без блока оборачивается: иначе вставленный барьер становится всем её телом.
    private StatementSyntax WrapStatement(StatementSyntax statement)
    {
        if (statement is EmptyStatementSyntax)
            return statement;

        if (statement is BlockSyntax)
            return (StatementSyntax)Visit(statement)!;

        return SyntaxFactory.Block(
            CreateWaitStatement(statement),
            (StatementSyntax)Visit(statement)!
        );
    }
}