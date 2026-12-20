window.pulpaChat = {
    setTheme: function (isDark) {
        const root = document.documentElement;
        if (isDark) {
            root.classList.add("dark");
            root.style.colorScheme = "dark";
        } else {
            root.classList.remove("dark");
            root.style.colorScheme = "light";
        }
        try {
            localStorage.setItem("pulpa.theme", isDark ? "dark" : "light");
        } catch {
            // Ignore storage errors in restricted contexts
        }
    },

    getStoredItem: function (key) {
        try {
            return localStorage.getItem(key);
        } catch {
            return null;
        }
    },

    setStoredItem: function (key, value) {
        try {
            localStorage.setItem(key, value);
            return true;
        } catch {
            return false;
        }
    },

    removeStoredItem: function (key) {
        try {
            localStorage.removeItem(key);
            return true;
        } catch {
            return false;
        }
    },

    autoResizeTextarea: function (element, maxHeight) {
        if (!element) return;
        const limit = maxHeight || 200;
        element.style.height = "auto";
        const nextHeight = Math.min(element.scrollHeight, limit);
        element.style.height = nextHeight + "px";
        element.style.overflowY = element.scrollHeight > limit ? "auto" : "hidden";
    },

    resetTextareaHeight: function (element) {
        if (!element) return;
        element.style.height = "auto";
        element.style.overflowY = "hidden";
    },

    scrollToBottom: function (element, smooth) {
        if (!element) return;
        element.scrollTo({
            top: element.scrollHeight,
            behavior: smooth ? "smooth" : "auto"
        });
    },

    copyToClipboard: async function (text) {
        if (!text) return false;
        try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                await navigator.clipboard.writeText(text);
                return true;
            }
        } catch {
            // Fallback below
        }

        try {
            const area = document.createElement("textarea");
            area.value = text;
            area.style.position = "fixed";
            area.style.opacity = "0";
            document.body.appendChild(area);
            area.focus();
            area.select();
            const ok = document.execCommand("copy");
            document.body.removeChild(area);
            return ok;
        } catch {
            return false;
        }
    },

    buildPrintableHtml: function (htmlContent, title, orientation) {
        const safeTitle = title || "Pulpa Chat Document";
        const pageOrientation = orientation === "landscape" ? "landscape" : "portrait";
        const generatedAt = new Date().toLocaleString("en-US", {
            dateStyle: "medium",
            timeStyle: "short"
        });

        return `<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <title>${safeTitle}</title>
    <style>
        @page { size: A4 ${pageOrientation}; margin: 18mm; }
        body {
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            color: #18181b;
            background: #ffffff;
            line-height: 1.65;
            font-size: 11pt;
            margin: 0;
            padding: 0;
        }
        .doc-header {
            border-bottom: 1px solid #e4e4e7;
            padding-bottom: 12px;
            margin-bottom: 20px;
            display: flex;
            justify-content: space-between;
            align-items: baseline;
        }
        .doc-brand {
            font-size: 9pt;
            text-transform: uppercase;
            letter-spacing: 0.08em;
            color: #6366f1;
            font-weight: 700;
        }
        .doc-meta {
            font-size: 8.5pt;
            color: #71717a;
        }
        h1 { font-size: 20pt; margin: 0 0 12px 0; color: #09090b; }
        h2 { font-size: 14pt; margin: 18px 0 8px 0; color: #18181b; }
        h3 { font-size: 12pt; margin: 14px 0 6px 0; color: #27272a; }
        p { margin: 0 0 10px 0; }
        ul, ol { margin: 0 0 12px 20px; }
        li { margin-bottom: 4px; }
        blockquote {
            border-left: 3px solid #6366f1;
            padding-left: 12px;
            color: #3f3f46;
            font-style: italic;
            margin: 12px 0;
        }
        pre {
            background: #f4f4f5;
            border: 1px solid #e4e4e7;
            border-radius: 6px;
            padding: 10px 12px;
            font-family: Consolas, monospace;
            font-size: 9.5pt;
            white-space: pre-wrap;
            word-break: break-word;
        }
    </style>
</head>
<body>
    <div class="doc-header">
        <span class="doc-brand">Pulpa Chat Studio</span>
        <span class="doc-meta">Generated ${generatedAt}</span>
    </div>
    <h1>${safeTitle}</h1>
    <div class="doc-content">${htmlContent || ""}</div>
</body>
</html>`;
    },

    exportHtmlToPdf: async function (htmlContent, title, fileName, orientation) {
        const safeFileName = (fileName || "pulpa-document.pdf").endsWith(".pdf")
            ? fileName
            : (fileName || "pulpa-document") + ".pdf";
        const pageOrientation = orientation === "landscape" ? "landscape" : "portrait";

        if (typeof window.html2pdf === "function") {
            const wrapper = document.createElement("div");
            wrapper.style.padding = "24px";
            wrapper.style.background = "#ffffff";
            wrapper.style.color = "#18181b";
            wrapper.style.fontFamily = "'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif";
            wrapper.style.lineHeight = "1.65";

            const generatedAt = new Date().toLocaleString("en-US", {
                dateStyle: "medium",
                timeStyle: "short"
            });

            wrapper.innerHTML = `
                <div style="border-bottom:1px solid #e4e4e7;padding-bottom:10px;margin-bottom:18px;display:flex;justify-content:space-between;align-items:center;">
                    <span style="font-size:11px;text-transform:uppercase;letter-spacing:0.08em;color:#6366f1;font-weight:700;">Pulpa Chat Studio</span>
                    <span style="font-size:11px;color:#71717a;">${generatedAt}</span>
                </div>
                <h1 style="font-size:22px;font-weight:700;margin:0 0 14px 0;color:#09090b;">${title || "Document"}</h1>
                <div style="font-size:13.5px;color:#18181b;">${htmlContent || ""}</div>
            `;

            const options = {
                margin: [14, 14, 14, 14],
                filename: safeFileName,
                image: { type: "jpeg", quality: 0.98 },
                html2canvas: { scale: 2, useCORS: true, backgroundColor: "#ffffff" },
                jsPDF: { unit: "mm", format: "a4", orientation: pageOrientation }
            };

            await window.html2pdf().set(options).from(wrapper).save();
            return true;
        }

        // Fallback to native print dialog if CDN library isn't available offline
        return window.pulpaChat.printHtmlDocument(htmlContent, title, orientation);
    },

    printHtmlDocument: function (htmlContent, title, orientation) {
        const printable = window.pulpaChat.buildPrintableHtml(htmlContent, title, orientation);
        const printWindow = window.open("", "_blank", "width=900,height=720");
        if (!printWindow) return false;
        printWindow.document.open();
        printWindow.document.write(printable);
        printWindow.document.close();
        printWindow.focus();
        setTimeout(() => {
            printWindow.print();
        }, 250);
        return true;
    }
};
