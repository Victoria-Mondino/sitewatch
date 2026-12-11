import { Fragment } from "react";

/** Minimal, safe markdown renderer for reports: ## headings, - bullets, **bold**. No raw HTML. */
function inline(text: string) {
  return text.split(/(\*\*[^*]+\*\*)/g).map((part, i) =>
    part.startsWith("**") && part.endsWith("**") ? <strong key={i} className="font-medium text-fg">{part.slice(2, -2)}</strong> : <Fragment key={i}>{part}</Fragment>,
  );
}

export function Markdown({ source }: { source: string }) {
  const blocks: React.ReactNode[] = [];
  let list: string[] = [];
  const flush = () => {
    if (list.length) {
      blocks.push(
        <ul key={`ul-${blocks.length}`} className="mb-4 space-y-1.5">
          {list.map((item, i) => (
            <li key={i} className="flex gap-2.5 text-sm leading-relaxed text-fg-muted">
              <span className="mt-2 h-1 w-1 shrink-0 rounded-full bg-brand" />
              <span>{inline(item)}</span>
            </li>
          ))}
        </ul>,
      );
      list = [];
    }
  };
  for (const raw of source.split("\n")) {
    const line = raw.trim();
    if (line.startsWith("- ") || line.startsWith("* ")) { list.push(line.slice(2)); continue; }
    flush();
    if (!line) continue;
    if (line.startsWith("#")) blocks.push(<h3 key={blocks.length} className="eyebrow mb-2 mt-5 first:mt-0">{line.replace(/^#+\s*/, "")}</h3>);
    else blocks.push(<p key={blocks.length} className="mb-3 text-sm leading-relaxed text-fg-muted">{inline(line)}</p>);
  }
  flush();
  return <div>{blocks}</div>;
}
