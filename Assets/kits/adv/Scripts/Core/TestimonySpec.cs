using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class TestimonySpec
    {
        public TestimonySpec(IReadOnlyList<StatementSpec> statements, string statementId, string evidenceId)
        {
            if (statements == null)
            {
                throw new ArgumentNullException(nameof(statements));
            }

            if (statements.Count == 0)
            {
                throw new ArgumentException("statements must have at least one statement", nameof(statements));
            }

            Statements = Array.AsReadOnly(SpecLists.UniqueById(statements, s => s.Id, nameof(statements)));
            StatementId = SpecLists.Id(statementId, nameof(statementId));
            EvidenceId = SpecLists.Id(evidenceId, nameof(evidenceId));
            if (Find(StatementId) == null)
            {
                throw new ArgumentException("the answer names the statement '" + StatementId + "', which is not one of the statements", nameof(statementId));
            }
        }

        // 書いた順に見せる。条件を満たさない文は飛ばす。
        public IReadOnlyList<StatementSpec> Statements { get; }

        // 突き付けて先へ進む文。揺さぶって初めて現れる文でもよい。
        public string StatementId { get; }

        public string EvidenceId { get; }

        public StatementSpec Find(string statementId)
        {
            return SpecLists.FindById(Statements, s => s.Id, statementId);
        }
    }
}
