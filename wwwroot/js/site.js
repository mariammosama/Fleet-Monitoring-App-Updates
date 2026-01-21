/**
 * Fleet Performance Application - Consolidated JS
 */

// --- Global Utilities ---
function toggleSidebar(show) {
    if (show) document.body.classList.remove("sidebar-hidden");
    else document.body.classList.add("sidebar-hidden");
}

document.addEventListener('DOMContentLoaded', () => {
    const toggleBtn = document.getElementById("sidebarToggle");
    const closeBtn = document.getElementById("closeSidebar");
    if (toggleBtn) toggleBtn.onclick = () => toggleSidebar(true);
    if (closeBtn) closeBtn.onclick = () => toggleSidebar(false);
});

// --- Reports Page Logic ---
let _reasonsData = [];

function initReports(reasonsData) {
    _reasonsData = reasonsData;
    populateFilterDropdowns();
}

function populateFilterDropdowns() {
    const p1 = document.getElementById('filterP1');
    if (!p1) return;
    const uniqueP1 = [...new Set(_reasonsData.map(r => r.Pareto1).filter(x => x))].sort();
    while (p1.options.length > 1) p1.remove(1);
    uniqueP1.forEach(v => p1.add(new Option(v, v)));
}

function updateFilterCascading() {
    const fp1 = document.getElementById('filterP1');
    const fp2 = document.getElementById('filterP2');
    const fp3 = document.getElementById('filterP3');
    if (!fp1 || !fp2 || !fp3) return;

    const v1 = fp1.value;
    const v2 = fp2.value;

    const currentP2 = fp2.value;
    while (fp2.options.length > 1) fp2.remove(1);
    const p2Options = [...new Set(_reasonsData.filter(r => !v1 || r.Pareto1 === v1).map(r => r.Pareto2).filter(x => x))].sort();
    p2Options.forEach(v => fp2.add(new Option(v, v)));
    if (p2Options.includes(currentP2)) fp2.value = currentP2;

    const currentP3 = fp3.value;
    while (fp3.options.length > 1) fp3.remove(1);
    const p3Options = [...new Set(_reasonsData.filter(r => (!v1 || r.Pareto1 === v1) && (!v2 || r.Pareto2 === v2)).map(r => r.Pareto3).filter(x => x))].sort();
    p3Options.forEach(v => fp3.add(new Option(v, v)));
    if (p3Options.includes(currentP3)) fp3.value = currentP3;
}

function applyFilters() {
    updateFilterCascading();
    const v1 = document.getElementById('filterP1')?.value;
    const v2 = document.getElementById('filterP2')?.value;
    const v3 = document.getElementById('filterP3')?.value;
    const activeBtn = document.querySelector('.tab-btn.active');
    const periodType = activeBtn ? activeBtn.dataset.type : 'all';
    
    // Custom Date Range
    const start = document.getElementById('startDate')?.value;
    const end = document.getElementById('endDate')?.value;

    let visibleCount = 0;
    document.querySelectorAll('.report-row').forEach(row => {
        const rp1 = row.dataset.p1 || "";
        const rp2 = row.dataset.p2 || "";
        const rp3 = row.dataset.p3 || "";
        const rDate = row.dataset.date || ""; // yyyy-MM-dd
        const rPeriods = row.dataset.period;
        let show = true;

        if (periodType === 'custom') {
            if (start && rDate < start) show = false;
            if (end && rDate > end) show = false;
        } else if (periodType !== 'all' && !rPeriods.split(' ').includes(periodType)) {
            show = false;
        }
        
        if (v1 && rp1 !== v1) show = false;
        if (v2 && rp2 !== v2) show = false;
        if (v3 && rp3 !== v3) show = false;
        
        row.style.display = show ? '' : 'none';
        if (show) visibleCount++;
    });
    const noData = document.getElementById('noDataRow');
    if (noData) noData.style.display = (visibleCount === 0) ? '' : 'none';
}

function filterReport(type, btn) {
    document.querySelectorAll('.tab-btn').forEach(b => b.classList.remove('active'));
    btn.classList.add('active');
    btn.dataset.type = type;

    const customDiv = document.getElementById('customDateContainer');
    if (customDiv) {
        customDiv.style.display = (type === 'custom') ? 'flex' : 'none';
    }

    applyFilters();
}

function exportReportsToExcel() {
    const table = document.getElementById('reportsTable');
    if (!table) return;

    const wb = XLSX.utils.book_new();
    const data = [];
    
    // Get Headers
    const headers = [];
    table.querySelectorAll('thead th').forEach((th, index) => {
        // Skip last column (Actions)
        if (index < table.querySelectorAll('thead th').length - 1) {
            headers.push(th.innerText.trim());
        }
    });
    data.push(headers);

    // Get Visible Rows
    table.querySelectorAll('tbody tr.report-row').forEach(row => {
        if (row.style.display !== 'none') {
            const rowData = [];
            row.querySelectorAll('td').forEach((td, index) => {
                // Skip last column (Actions)
                if (index < row.querySelectorAll('td').length - 1) {
                    rowData.push(td.innerText.trim());
                }
            });
            data.push(rowData);
        }
    });

    const ws = XLSX.utils.aoa_to_sheet(data);
    XLSX.utils.book_append_sheet(wb, ws, "Justification Log");
    
    const timestamp = new Date().toISOString().slice(0, 10);
    XLSX.writeFile(wb, `Justification_Log_${timestamp}.xlsx`);
}

function resetFilters() {
    if (document.getElementById('filterP1')) document.getElementById('filterP1').value = "";
    if (document.getElementById('filterP2')) document.getElementById('filterP2').value = "";
    if (document.getElementById('filterP3')) document.getElementById('filterP3').value = "";
    applyFilters();
}

function openEditModal(id, p1Msg, p2Msg, p3Msg) {
    document.getElementById('editId').value = id;
    document.getElementById('editModal').style.display = 'block';
    const editP1 = document.getElementById('editP1');
    const uniqueP1 = [...new Set(_reasonsData.map(r => r.Pareto1).filter(x => x))];
    editP1.innerHTML = '<option value="">Select...</option>';
    uniqueP1.forEach(v => {
        const opt = document.createElement('option');
        opt.value = v;
        opt.innerText = v;
        editP1.appendChild(opt);
    });
    editP1.value = p1Msg;
    onEditP1Change();
    if (p2Msg) {
        document.getElementById('editP2').value = p2Msg;
        onEditP2Change();
        if (p3Msg) document.getElementById('editP3').value = p3Msg;
    }
}

function closeEditModal() {
    document.getElementById('editModal').style.display = 'none';
}

function onEditP1Change() {
    const val1 = document.getElementById('editP1').value;
    const p2 = document.getElementById('editP2');
    const div2 = document.getElementById('divEditP2');
    const div3 = document.getElementById('divEditP3');
    p2.innerHTML = '<option value="">Select...</option>';
    div2.style.display = 'none';
    div3.style.display = 'none';
    document.getElementById('editP3').innerHTML = '<option value="">Select...</option>';
    if (!val1) return;
    const possibleP2 = [...new Set(_reasonsData.filter(r => r.Pareto1 == val1).map(r => r.Pareto2).filter(x => x))];
    if (possibleP2.length > 0) {
        div2.style.display = 'block';
        possibleP2.forEach(v => p2.add(new Option(v, v)));
    }
}

function onEditP2Change() {
    const val1 = document.getElementById('editP1').value;
    const val2 = document.getElementById('editP2').value;
    const p3 = document.getElementById('editP3');
    const div3 = document.getElementById('divEditP3');
    p3.innerHTML = '<option value="">Select...</option>';
    div3.style.display = 'none';
    if (!val1 || !val2) return;
    const possibleP3 = [...new Set(_reasonsData.filter(r => r.Pareto1 == val1 && r.Pareto2 == val2).map(r => r.Pareto3).filter(x => x))];
    if (possibleP3.length > 0) {
        div3.style.display = 'block';
        possibleP3.forEach(v => p3.add(new Option(v, v)));
    }
}

window.onclick = function(event) {
    const modal = document.getElementById('editModal');
    if (event.target == modal) closeEditModal();
}

// --- Statistics Page Logic ---
let _statsRawData = [];
let chart1 = null, chart2 = null, chart3 = null;
let activeP1 = null, activeP2 = null;

const paretoOptions = {
    responsive: true,
    maintainAspectRatio: false,
    interaction: { mode: 'index', intersect: false },
    scales: {
        y: { type: 'linear', display: true, position: 'left', beginAtZero: true, title: { display: true, text: 'Frequency' }, grid: { color: '#f0f0f0' } },
        y1: { type: 'linear', display: true, position: 'right', min: 0, max: 100, title: { display: true, text: 'Cumulative %' }, grid: { display: false } },
        x: { grid: { display: false } }
    },
    plugins: { legend: { display: true, position: 'bottom', labels: { usePointStyle: true } } },
    onClick: (e, items, chart) => {
        if (items.length > 0) {
            const idx = items[0].index;
            const label = chart.data.labels[idx];
            handleChartClick(chart.canvas.id, label);
        }
    }
};

function initStatistics(rawData, intervalLabels, intervalCounts) {
    _statsRawData = rawData;
    
    Chart.defaults.font.family = "'Inter', sans-serif";
    Chart.defaults.color = '#606060';

    updateCharts();

    // Interval Chart
    if (document.getElementById('intervalChart')) {
        const totalIntervals = intervalCounts.reduce((a, b) => a + b, 0);
        let cumulative = 0;
        const cumulativePercentages = intervalCounts.map(count => {
            cumulative += count;
            return totalIntervals > 0 ? (cumulative / totalIntervals * 100).toFixed(1) : 0;
        });

        new Chart(document.getElementById('intervalChart'), {
            type: 'bar',
            data: {
                labels: intervalLabels.map((label, i) => {
                    const count = intervalCounts[i];
                    const pct = totalIntervals > 0 ? (count / totalIntervals * 100).toFixed(1) : 0;
                    return [label, pct + '%'];
                }),
                datasets: [
                    { 
                        label: 'Delay Count', 
                        data: intervalCounts, 
                        backgroundColor: '#f26522', 
                        borderRadius: 4,
                        order: 2,
                        yAxisID: 'y'
                    },
                    {
                        label: 'Cumulative %',
                        data: cumulativePercentages,
                        type: 'line',
                        borderColor: '#4B5563',
                        backgroundColor: '#4B5563',
                        borderWidth: 2,
                        pointRadius: 4,
                        tension: 0.1,
                        order: 1,
                        yAxisID: 'y1'
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                plugins: { 
                    legend: { display: true, position: 'bottom' },
                    tooltip: {
                        callbacks: {
                            label: function(context) {
                                let label = context.dataset.label || '';
                                if (label) label += ': ';
                                if (context.datasetIndex === 0) {
                                    const val = context.parsed.y;
                                    const pct = totalIntervals > 0 ? (val / totalIntervals * 100).toFixed(1) : 0;
                                    label += val + ' (' + pct + '%)';
                                } else {
                                    label += context.parsed.y + '%';
                                }
                                return label;
                            }
                        }
                    }
                },
                scales: { 
                    y: { 
                        type: 'linear',
                        display: true,
                        position: 'left',
                        beginAtZero: true,
                        title: { display: true, text: 'Frequency' },
                        grid: { color: '#f0f0f0' }
                    },
                    y1: {
                        type: 'linear',
                        display: true,
                        position: 'right',
                        min: 0,
                        max: 100,
                        title: { display: true, text: 'Cumulative %' },
                        grid: { display: false }
                    },
                    x: { grid: { display: false } } 
                }
            }
        });
    }

    // Export Logic
    document.getElementById("exportExcel")?.addEventListener("click", () => {
         const wb = XLSX.utils.book_new();
         function addSheet(data, title) { XLSX.utils.book_append_sheet(wb, XLSX.utils.aoa_to_sheet(data), title); }
         
         const p1D = aggregate(_statsRawData, 'Pareto1');
         const p2D = aggregate(_statsRawData, 'Pareto2');
         const p3D = aggregate(_statsRawData, 'Pareto3');
         
         let d = [["Category", "Count"]]; p1D.forEach(x=>d.push([x.label, x.count])); addSheet(d, "Pareto 1");
         d = [["Sub-Category", "Count"]]; p2D.forEach(x=>d.push([x.label, x.count])); addSheet(d, "Pareto 2");
         d = [["Detail", "Count"]]; p3D.forEach(x=>d.push([x.label, x.count])); addSheet(d, "Pareto 3");
         
         XLSX.writeFile(wb, "Fleet_Analysis.xlsx");
    });
}

function aggregate(data, key) {
    const map = new Map();
    data.forEach(item => {
        const val = item[key];
        if (val) map.set(val, (map.get(val) || 0) + 1);
    });
    return Array.from(map, ([k, v]) => ({ label: k, count: v })).sort((a, b) => b.count - a.count);
}

function prepareParetoData(aggregatedData) {
    const total = aggregatedData.reduce((sum, item) => sum + item.count, 0);
    let cumulative = 0;
    const labels = [];
    const counts = [];
    const percentages = [];
    aggregatedData.forEach(item => {
        cumulative += item.count;
        labels.push(item.label);
        counts.push(item.count);
        percentages.push(total > 0 ? (cumulative / total * 100).toFixed(1) : 0);
    });
    return { labels, counts, percentages };
}

function updateCharts() {
    const p1Agg = aggregate(_statsRawData, 'Pareto1');
    const { labels: p1L, counts: p1C, percentages: p1P } = prepareParetoData(p1Agg);
    const p1BgColors = p1L.map(l => l === activeP1 ? '#1E3A8A' : (activeP1 ? '#9CA3AF' : '#1E3A8A'));

    if (chart1) {
        chart1.data.labels = p1L;
        chart1.data.datasets[0].data = p1C;
        chart1.data.datasets[0].backgroundColor = p1BgColors;
        chart1.data.datasets[1].data = p1P;
        chart1.update();
    } else if (document.getElementById('paretoChart1')) {
        chart1 = new Chart(document.getElementById('paretoChart1'), {
            type: 'bar',
            data: { labels: p1L, datasets: [
                { label: 'Frequency', data: p1C, backgroundColor: p1BgColors, borderRadius: 4, order: 2, yAxisID: 'y' },
                { label: 'Cumulative %', data: p1P, type: 'line', borderColor: '#4B5563', backgroundColor: '#4B5563', borderWidth: 2, pointRadius: 4, tension: 0.1, order: 1, yAxisID: 'y1' }
            ]},
            options: paretoOptions
        });
    }

    let dataForP2 = _statsRawData;
    if (activeP1) dataForP2 = _statsRawData.filter(r => r.Pareto1 === activeP1);
    const p2Agg = aggregate(dataForP2, 'Pareto2');
    const { labels: p2L, counts: p2C, percentages: p2P } = prepareParetoData(p2Agg);
    const p2BgColors = p2L.map(l => l === activeP2 ? '#2563EB' : (activeP2 ? '#9CA3AF' : '#2563EB'));
    
    if (chart2) {
        chart2.data.labels = p2L;
        chart2.data.datasets[0].data = p2C;
        chart2.data.datasets[0].backgroundColor = p2BgColors;
        chart2.data.datasets[1].data = p2P;
        chart2.update();
    } else if (document.getElementById('paretoChart2')) {
        chart2 = new Chart(document.getElementById('paretoChart2'), {
            type: 'bar',
            data: { labels: p2L, datasets: [
                { label: 'Frequency', data: p2C, backgroundColor: p2BgColors, borderRadius: 4, order: 2, yAxisID: 'y' },
                { label: 'Cumulative %', data: p2P, type: 'line', borderColor: '#4B5563', backgroundColor: '#4B5563', borderWidth: 2, pointRadius: 4, tension: 0.1, order: 1, yAxisID: 'y1' }
            ]},
            options: paretoOptions
        });
    }

    let dataForP3 = dataForP2;
    if (activeP2) dataForP3 = dataForP2.filter(r => r.Pareto2 === activeP2);
    const p3Agg = aggregate(dataForP3, 'Pareto3');
    const { labels: p3L, counts: p3C, percentages: p3P } = prepareParetoData(p3Agg);
    
    if (chart3) {
        chart3.data.labels = p3L;
        chart3.data.datasets[0].data = p3C;
        chart3.data.datasets[1].data = p3P;
        chart3.update();
    } else if (document.getElementById('paretoChart3')) {
        chart3 = new Chart(document.getElementById('paretoChart3'), {
            type: 'bar',
            data: { labels: p3L, datasets: [
                { label: 'Frequency', data: p3C, backgroundColor: '#60A5FA', borderRadius: 4, order: 2, yAxisID: 'y' },
                { label: 'Cumulative %', data: p3P, type: 'line', borderColor: '#4B5563', backgroundColor: '#4B5563', borderWidth: 2, pointRadius: 4, tension: 0.1, order: 1, yAxisID: 'y1' }
            ]},
            options: paretoOptions
        });
    }
}

function handleChartClick(canvasId, label) {
    if (canvasId === 'paretoChart1') {
        if (activeP1 === label) { activeP1 = null; activeP2 = null; }
        else { activeP1 = label; activeP2 = null; }
    }
    else if (canvasId === 'paretoChart2') {
        if (activeP2 === label) activeP2 = null;
        else activeP2 = label;
    }
    updateCharts();
}
