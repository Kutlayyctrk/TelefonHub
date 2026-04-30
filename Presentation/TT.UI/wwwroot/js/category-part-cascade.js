function initCategoryPartCascade(categorySelectId, partSelectId, selectedPartId) {
    var categorySelect = document.getElementById(categorySelectId);
    var partSelect = document.getElementById(partSelectId);
    if (!categorySelect || !partSelect) return;

    function loadParts(categoryId, preselectPartId) {
        partSelect.innerHTML = '<option value="">Se\u00e7iniz</option>';
        if (!categoryId) return;

        fetch('/Part/GetByCategory?categoryId=' + categoryId)
            .then(function (response) { return response.json(); })
            .then(function (parts) {
                parts.forEach(function (p) {
                    var option = document.createElement('option');
                    option.value = p.id;
                    var stockLabel = p.stockQuantity > 0
                        ? ' (Stok: ' + p.stockQuantity + ')'
                        : ' (Stok: 0 \u26a0\ufe0f)';
                    option.textContent = p.name + stockLabel;
                    option.setAttribute('data-stock', p.stockQuantity);
                    option.setAttribute('data-purchase-price', p.purchasePrice);
                    if (preselectPartId && p.id == preselectPartId) {
                        option.selected = true;
                    }
                    partSelect.appendChild(option);
                });
                // If Select2 is active on the part select, destroy and re-init to pick up new options
                if (typeof $ !== 'undefined' && $.fn.select2) {
                    var $part = $(partSelect);
                    if ($part.data('select2')) {
                        var s2opts = $part.data('select2').options.options;
                        $part.select2('destroy').select2(s2opts);
                    }
                }
            });
    }

    // Use jQuery change event if available (required for Select2 compatibility)
    if (typeof $ !== 'undefined') {
        $(categorySelect).on('change', function () {
            loadParts(this.value, null);
        });
    } else {
        categorySelect.addEventListener('change', function () {
            loadParts(this.value, null);
        });
    }

    // On page load, if category is already selected, load its parts
    if (categorySelect.value) {
        loadParts(categorySelect.value, selectedPartId || null);
    }
}
