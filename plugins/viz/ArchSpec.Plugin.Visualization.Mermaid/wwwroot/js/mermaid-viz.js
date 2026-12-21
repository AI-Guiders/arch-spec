(function () {
    'use strict';

    var mermaidPromise = null;
    var lastThemeDark = null;
    var renderSeq = 0;
    var panInstances = new Map();
    var escapeHandlers = new Map();

    async function loadMermaidModules() {
        if (!mermaidPromise) {
            mermaidPromise = (async function () {
                var mod = await import('https://cdn.jsdelivr.net/npm/mermaid@12.4.1/dist/mermaid.esm.min.mjs');
                var mermaid = mod.default || mod;
                try {
                    var elkMod = await import('https://cdn.jsdelivr.net/npm/@mermaid-js/layout-elk@1.0.2/dist/mermaid-layout-elk.esm.min.mjs');
                    var elkLayouts = elkMod.default || elkMod;
                    if (mermaid.registerLayoutLoaders && elkLayouts) {
                        mermaid.registerLayoutLoaders(elkLayouts);
                    }
                } catch (e) {
                    // Fallback to built-in layout if ELK bundle is unavailable
                }
                return mermaid;
            })();
        }
        var m = await mermaidPromise;
        var isDark = document.querySelector('.page.scheme-light') === null;
        if (lastThemeDark !== isDark) {
            lastThemeDark = isDark;
            m.initialize({
                startOnLoad: false,
                securityLevel: 'loose',
                theme: isDark ? 'dark' : 'default',
                themeVariables: isDark ? {
                    lineColor: '#cbd5e1',
                    arrowheadColor: '#cbd5e1',
                    clusterBkg: '#161b22',
                    clusterBorder: '#475569',
                    titleColor: '#f1f5f9',
                    edgeLabelBackground: '#0d1117',
                    fontSize: '15px',
                    fontFamily: 'Segoe UI, system-ui, -apple-system, sans-serif'
                } : {
                    lineColor: '#334155',
                    clusterBkg: '#f8fafc',
                    clusterBorder: '#94a3b8',
                    fontSize: '15px',
                    fontFamily: 'Segoe UI, system-ui, -apple-system, sans-serif'
                },
                flowchart: {
                    htmlLabels: true,
                    useMaxWidth: false,
                    nodeSpacing: 36,
                    rankSpacing: 55
                }
            });
        }
        return m;
    }

    function extractLayerId(nodeEl) {
        var b = nodeEl.querySelector('b');
        if (b && b.textContent) {
            return b.textContent.trim();
        }
        var rawId = nodeEl.getAttribute('data-id') || nodeEl.id || '';
        var match = /^flowchart-(.+)-\d+$/.exec(rawId);
        if (match) {
            return match[1];
        }
        var label = nodeEl.textContent ? nodeEl.textContent.trim() : '';
        return label.split(/\s+/)[0] || rawId;
    }

    function destroyPanZoom(elementId) {
        var prev = panInstances.get(elementId);
        if (prev) {
            try { prev.destroy(); } catch (e) { }
            panInstances.delete(elementId);
        }
        var esc = escapeHandlers.get(elementId);
        if (esc) {
            document.removeEventListener('keydown', esc);
            escapeHandlers.delete(elementId);
        }
    }

    window.archspecMermaid = {
        render: async function (elementId, source, dotNetRef, clickable) {
            var host = document.getElementById(elementId);
            if (!host) return;

            destroyPanZoom(elementId);

            if (!source || !source.trim()) {
                host.innerHTML = '<div class="empty-state">Dark Cockpit: all clear (0 violations).</div>';
                return;
            }

            try {
                var mermaid = await loadMermaidModules();
                renderSeq += 1;
                var svgId = 'mermaid_svg_' + renderSeq;
                var out = await mermaid.render(svgId, source);
                host.innerHTML = out.svg;

                var svg = host.querySelector('svg');
                var wasPanned = false;

                if (svg) {
                    svg.style.width = '100%';
                    svg.style.height = '100%';
                    svg.style.maxWidth = 'none';

                    if (typeof window.svgPanZoom === 'function') {
                        var pz = window.svgPanZoom(svg, {
                            zoomEnabled: true,
                            panEnabled: true,
                            mouseWheelZoomEnabled: true,
                            dblClickZoomEnabled: false,
                            controlIconsEnabled: false,
                            fit: true,
                            center: true,
                            minZoom: 0.15,
                            maxZoom: 10,
                            zoomScaleSensitivity: 0.25,
                            onPan: function () {
                                wasPanned = true;
                            }
                        });
                        panInstances.set(elementId, pz);

                        host.addEventListener('pointerdown', function () {
                            wasPanned = false;
                        }, { capture: true });
                    }
                }

                if (clickable && dotNetRef) {
                    var nodes = host.querySelectorAll('.node');
                    nodes.forEach(function (nodeEl) {
                        var rawId = nodeEl.getAttribute('data-id') || nodeEl.id || '';
                        if (rawId.indexOf('leg_') !== -1) {
                            return;
                        }
                        var layerId = extractLayerId(nodeEl);
                        if (!layerId || layerId.indexOf('leg_') === 0) {
                            return;
                        }
                        nodeEl.style.cursor = 'pointer';
                        nodeEl.addEventListener('click', function (ev) {
                            if (wasPanned) {
                                wasPanned = false;
                                return;
                            }
                            ev.stopPropagation();
                            dotNetRef.invokeMethodAsync('HandleNodeClicked', layerId, Boolean(ev.ctrlKey || ev.metaKey));
                        });
                    });

                    if (svg) {
                        svg.addEventListener('click', function () {
                            if (wasPanned) {
                                wasPanned = false;
                                return;
                            }
                            dotNetRef.invokeMethodAsync('HandleCanvasClicked');
                        });
                    }

                    var onEsc = function (ev) {
                        if (!document.getElementById(elementId)) return;
                        if (ev.key === 'Escape') {
                            dotNetRef.invokeMethodAsync('HandleEscapePressed');
                            return;
                        }
                        if (ev.code === 'KeyL' && !ev.ctrlKey && !ev.altKey && !ev.metaKey) {
                            var tag = ev.target && ev.target.tagName ? ev.target.tagName.toUpperCase() : '';
                            if (tag !== 'INPUT' && tag !== 'TEXTAREA' && tag !== 'SELECT') {
                                dotNetRef.invokeMethodAsync('HandleLegendToggle');
                            }
                        }
                    };
                    document.addEventListener('keydown', onEsc);
                    escapeHandlers.set(elementId, onEsc);
                }
            } catch (err) {
                host.innerHTML = '<pre class="mermaid-error">' + String(err) + '</pre>';
            }
        },
        fit: function (elementId) {
            var pz = panInstances.get(elementId);
            if (!pz) return;
            pz.resize();
            pz.fit();
            pz.center();
        },
        zoomIn: function (elementId) {
            var pz = panInstances.get(elementId);
            if (pz) pz.zoomIn();
        },
        zoomOut: function (elementId) {
            var pz = panInstances.get(elementId);
            if (pz) pz.zoomOut();
        },
        resetZoom: function (elementId) {
            var pz = panInstances.get(elementId);
            if (!pz) return;
            pz.zoom(1);
            pz.center();
        }
    };
})();
