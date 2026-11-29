namespace ZaggyCode.Modules.LanguageRuntime.CSharp;

public class LineSemaphoreRewriter(CSharpSettings settings, string semaphoreAccessExpression) : CSharpSyntaxRewriter
{
    private readonly bool _useTopLevelStatements = settings.UseTopLevelStatements;
    private readonly string _semaphoreAccessExpression = semaphoreAccessExpression;
    private readonly List<int> _statementLines = [];

    // Строки пользовательского кода (1-based), перед которыми вставлен барьер.
    public IReadOnlyList<int> StatementLines => _statementLines;

    // Вспомогательный метод для создания вызова .Wait()
    private StatementSyntax CreateWaitStatement()
    {
        InvocationExpressionSyntax waitInvocation = SyntaxFactory.InvocationExpression(
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                SyntaxFactory.ParseExpression(_semaphoreAccessExpression),
                SyntaxFactory.IdentifierName("Wait")
            )
        );

        return SyntaxFactory.ExpressionStatement(waitInvocation);
    }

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
                    _statementLines.Add(GetSourceLine(globalStatement));
                    StatementSyntax waitStatement = CreateWaitStatement();
                    newGlobalMembers = newGlobalMembers.Add(SyntaxFactory.GlobalStatement(waitStatement));
                }

                // Добавляем оригинальный член
                newGlobalMembers = newGlobalMembers.Add((MemberDeclarationSyntax)Visit(member));
            }

            return node.WithMembers(newGlobalMembers);
        }

        // Если не Top-level, передаем управление дальше по дереву (сработает VisitMethodDeclaration)
        return base.VisitCompilationUnit(node);
    }

    // Обработка классического метода Main (если !_useTopLevelStatements)
    public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        // Если это не Main или у него нет тела, оставляем как есть
        if (!_useTopLevelStatements && node.Identifier.Text == "Main" && node.Body != null)
        {
            SyntaxList<StatementSyntax> newStatements = SyntaxFactory.List<StatementSyntax>();

            foreach (StatementSyntax statement in node.Body.Statements)
            {
                // Не добавляем семафор перед фигурными скобками или пустыми стейтментами
                if (statement is not BlockSyntax and not EmptyStatementSyntax)
                {
                    _statementLines.Add(GetSourceLine(statement));
                    newStatements = newStatements.Add(CreateWaitStatement());
                }

                // Добавляем оригинальный стейтмент
                newStatements = newStatements.Add((StatementSyntax)Visit(statement));
            }

            // Возвращаем метод с измененным телом
            return node.WithBody(node.Body.WithStatements(newStatements));
        }

        return base.VisitMethodDeclaration(node);
    }

    private static int GetSourceLine(SyntaxNode node)
        => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
}