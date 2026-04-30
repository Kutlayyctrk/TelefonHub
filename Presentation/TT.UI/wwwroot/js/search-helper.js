/**
/**
 * Global Search Helper for TamirTown
 * Provides Turkish-aware normalization and multi-keyword matching.
 */
window.TT = window.TT || {};

(function() {
    /**
     * Normalizes a string for search: 
     * - Converts to lowercase using Turkish rules (I -> ı, İ -> i)
     * - Removes extra spaces
     * @param {string} str 
     * @returns {string}
     */
    TT.normalize = function(str) {
        if (!str) return '';
        return str
            .replace(/I/g, '\u0131')       // I (U+0049) -> ı before lowercase
            .replace(/\u0130/g, 'i')        // İ (U+0130) -> i before lowercase
            .toLocaleLowerCase('tr-TR')
            .replace(/\u0307/g, '')          // strip combining dot above (iOS Safari safety net)
            .replace(/ı/g, 'i')
            .trim()
            .replace(/\s+/g, ' ');
    };

    /**
     * Checks if a target string matches a query string using multi-keyword matching.
     * All words in the query must be present in the target (in any order).
     * @param {string} targetStr The text to search within (e.g., from data-search)
     * @param {string} queryStr The user's input
     * @returns {boolean}
     */
    TT.matches = function(targetStr, queryStr) {
        const query = TT.normalize(queryStr);
        if (!query) return true;

        const target = TT.normalize(targetStr);
        if (!target) return false;

        const queryWords = query.split(' ');
        
        // All query words must be found in the target string
        return queryWords.every(word => target.indexOf(word) !== -1);
    };

    /**
     * Common filter application logic for rows with data-search attribute.
     * @param {NodeList|Array} rows List of DOM elements to filter
     * @param {string} query User search input
     * @param {Function} extraFilters Optional callback for additional filtering (status, brand, etc.)
     * @returns {number} Count of visible rows
     */
    TT.applyListFilters = function(rows, query, extraFilters) {
        let visibleCount = 0;
        rows.forEach(row => {
            const searchData = row.getAttribute('data-search') || '';
            let isMatch = TT.matches(searchData, query);
            
            if (isMatch && typeof extraFilters === 'function') {
                isMatch = extraFilters(row);
            }
            
            row.style.display = isMatch ? '' : 'none';
            if (isMatch) visibleCount++;
        });
        return visibleCount;
    };
})();
