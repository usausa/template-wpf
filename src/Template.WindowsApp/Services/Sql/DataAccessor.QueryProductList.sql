SELECT
    *
FROM
    Product
/*% if (IsNotNull(keyword)) { */
WHERE
    Code LIKE /*@ keyword */'' ESCAPE '\'
    OR Name LIKE /*@ keyword */'' ESCAPE '\'
/*% } */
ORDER BY
/*% if (desc) { */
    /*# sort */Code DESC,
/*% } else { */
    /*# sort */Code,
/*% } */
    Code
LIMIT
    /*@ limit */15
OFFSET
    /*@ offset */0
