-- =============================================================================
-- crm-connector-lab SQL Practice & Reporting Queries
-- Demonstrates: INNER/LEFT JOINs, GROUP BY + HAVING, Conditional Aggregation,
-- CTEs, EXISTS, and Window Functions (ROW_NUMBER, RANK, SUM OVER, LAG).
-- =============================================================================

-- 1. LEFT JOIN: List every contact with their account (including unassigned contacts)
SELECT
    c.Id,
    c.FirstName || ' ' || c.LastName AS FullName,
    c.Email,
    c.JobTitle,
    c.Source,
    COALESCE(a.Name, '(Unassigned)') AS AccountName,
    a.Industry
FROM Contacts c
LEFT JOIN Accounts a ON c.AccountId = a.Id
ORDER BY AccountName, c.LastName, c.FirstName;

-- 2. Multi-table JOIN + GROUP BY + HAVING + Conditional Aggregation:
--    Account pipeline summary for accounts with > $10,000 in active/won pipeline
SELECT
    a.Id AS AccountId,
    a.Name AS AccountName,
    COUNT(DISTINCT c.Id) AS ContactCount,
    COUNT(DISTINCT d.Id) AS TotalDeals,
    COALESCE(SUM(CASE WHEN d.Stage = 'ClosedWon' THEN d.Amount ELSE 0 END), 0) AS WonRevenue,
    COALESCE(SUM(CASE WHEN d.Stage NOT IN ('ClosedWon', 'ClosedLost') THEN d.Amount ELSE 0 END), 0) AS OpenPipeline,
    COALESCE(SUM(d.Amount), 0) AS TotalDealValue
FROM Accounts a
LEFT JOIN Contacts c ON c.AccountId = a.Id
LEFT JOIN Deals d    ON d.AccountId = a.Id
GROUP BY a.Id, a.Name
HAVING COALESCE(SUM(d.Amount), 0) > 10000
ORDER BY TotalDealValue DESC;

-- 3. Window Function (ROW_NUMBER) + CTE:
--    Top 2 largest deals per account
WITH RankedDeals AS (
    SELECT
        d.Id AS DealId,
        a.Name AS AccountName,
        d.Title,
        d.Stage,
        d.Amount,
        ROW_NUMBER() OVER (
            PARTITION BY d.AccountId
            ORDER BY d.Amount DESC, d.Id ASC
        ) AS DealRankInAccount
    FROM Deals d
    INNER JOIN Accounts a ON d.AccountId = a.Id
)
SELECT
    DealId,
    AccountName,
    Title,
    Stage,
    Amount,
    DealRankInAccount
FROM RankedDeals
WHERE DealRankInAccount <= 2
ORDER BY AccountName, DealRankInAccount;

-- 4. Window Function (RANK & DENSE_RANK + Share of Account Pipeline):
--    Compare each deal's share against its account total
SELECT
    d.Id AS DealId,
    a.Name AS AccountName,
    d.Title,
    d.Amount,
    SUM(d.Amount) OVER (PARTITION BY d.AccountId) AS AccountTotal,
    ROUND(
        100.0 * d.Amount / NULLIF(SUM(d.Amount) OVER (PARTITION BY d.AccountId), 0),
        2
    ) AS PctOfAccountTotal,
    DENSE_RANK() OVER (ORDER BY d.Amount DESC) AS GlobalValueRank
FROM Deals d
INNER JOIN Accounts a ON d.AccountId = a.Id
ORDER BY d.Amount DESC;

-- 5. Running Total + LAG() Window Function:
--    Chronological ClosedWon deal trend and deal-over-deal amount delta
SELECT
    d.Id AS DealId,
    a.Name AS AccountName,
    d.Title,
    d.CloseDate,
    d.Amount,
    SUM(d.Amount) OVER (
        ORDER BY d.CloseDate, d.Id
        ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
    ) AS RunningWonRevenue,
    d.Amount - LAG(d.Amount, 1, d.Amount) OVER (
        ORDER BY d.CloseDate, d.Id
    ) AS DeltaFromPreviousWonDeal
FROM Deals d
INNER JOIN Accounts a ON d.AccountId = a.Id
WHERE d.Stage = 'ClosedWon'
ORDER BY d.CloseDate, d.Id;

-- 6. EXISTS Subquery:
--    Accounts synced via Connector that have not yet closed a won deal
SELECT
    a.Id,
    a.Name,
    a.City
FROM Accounts a
WHERE EXISTS (
    SELECT 1
    FROM Contacts c
    WHERE c.AccountId = a.Id
      AND c.Source = 'Connector'
)
AND NOT EXISTS (
    SELECT 1
    FROM Deals d
    WHERE d.AccountId = a.Id
      AND d.Stage = 'ClosedWon'
);
