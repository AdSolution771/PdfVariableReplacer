window.renderChart = (id, canvas, type, labels, dataOrDatasets, colors, options = {}) => {
    // Thorough cleanup of old chart instances
    if (window.charts && window.charts[id]) {
        window.charts[id].destroy();
        delete window.charts[id];
    }
    if (!window.charts) window.charts = {};

    const ctx = canvas.getContext('2d');

    // Check if labels and data are valid
    if (!labels) {
        console.warn('No labels provided to renderChart for id:', id);
        return;
    }

    let datasets = [];
    if (Array.isArray(dataOrDatasets) && dataOrDatasets.length > 0 && typeof dataOrDatasets[0] === 'object' && dataOrDatasets[0].data) {
        // Multi-series data (array of dataset objects)
        datasets = dataOrDatasets.map((ds, index) => ({
            label: ds.label || `Series ${index + 1}`,
            data: ds.data,
            backgroundColor: ds.backgroundColor || colors[index % colors.length],
            borderColor: ds.borderColor || colors[index % colors.length],
            borderWidth: 1,
            fill: options.fill !== undefined ? options.fill : false,
            tension: 0.4
        }));
    } else {
        // Single series data
        datasets = [{
            data: dataOrDatasets,
            backgroundColor: colors,
            borderWidth: 1,
            borderColor: 'rgba(255,255,255,0.2)'
        }];
    }

    const config = {
        type: type === 'horizontalBar' ? 'bar' : type,
        data: {
            labels: labels,
            datasets: datasets
        },
        options: {
            indexAxis: type === 'horizontalBar' ? 'y' : 'x',
            responsive: true,
            maintainAspectRatio: options.maintainAspectRatio !== undefined ? options.maintainAspectRatio : false,
            animation: {
                duration: 400
            },
            plugins: {
                legend: {
                    display: datasets.length > 1 || type === 'pie' || type === 'doughnut',
                    position: (type === 'pie' || type === 'doughnut') ? 'right' : 'bottom',
                    labels: {
                        boxWidth: 10,
                        padding: 10,
                        font: { size: 10, family: 'Inter, system-ui' },
                        usePointStyle: true
                    }
                },
                tooltip: {
                    backgroundColor: 'rgba(0,0,0,0.8)',
                    padding: 10,
                    titleFont: { size: 12 },
                    bodyFont: { size: 12 }
                }
            },
            ...options
        }
    };

    window.charts[id] = new Chart(ctx, config);

    // Ensure we only have one ResizeObserver per canvas
    if (!window.chartObservers) window.chartObservers = {};
    if (!window.chartObservers[id]) {
        window.chartObservers[id] = new ResizeObserver(() => {
            if (window.charts[id]) {
                window.charts[id].resize();
            }
        });
        window.chartObservers[id].observe(canvas.parentElement);
    }
};

window.initSortable = (element, dotNetHelper) => {
    if (element._sortable) {
        element._sortable.destroy();
    }
    element._sortable = new Sortable(element, {
        animation: 150,
        ghostClass: 'sortable-ghost',
        handle: '.widget-container-drag-handle',
        onEnd: (evt) => {
            dotNetHelper.invokeMethodAsync('OnReorder', evt.oldIndex, evt.newIndex);
        }
    });
};
