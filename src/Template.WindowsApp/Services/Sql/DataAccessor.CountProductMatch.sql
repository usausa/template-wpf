SELECT
    COUNT(*)
FROM
    Product
/*% if (IsNotNull(keyword)) { */
WHERE
    Code LIKE /*@ keyword */'' ESCAPE '\'
    OR Name LIKE /*@ keyword */'' ESCAPE '\'
/*% } */
