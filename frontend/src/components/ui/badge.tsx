import type { HTMLAttributes } from "react";
import { cn } from "../../lib/utils";

const statusColors: Record<string, string> = {
  Active: "border-emerald-300/15 bg-emerald-300/[0.08] text-emerald-200",
  Paid: "border-emerald-300/15 bg-emerald-300/[0.08] text-emerald-200",
  Done: "border-emerald-300/15 bg-emerald-300/[0.08] text-emerald-200",
  Completed: "border-emerald-300/15 bg-emerald-300/[0.08] text-emerald-200",
  InProgress: "border-sky-300/15 bg-sky-300/[0.08] text-sky-200",
  Sent: "border-sky-300/15 bg-sky-300/[0.08] text-sky-200",
  Open: "border-amber-300/15 bg-amber-300/[0.08] text-amber-200",
  Overdue: "border-rose-300/15 bg-rose-300/[0.08] text-rose-200",
  Blocked: "border-rose-300/15 bg-rose-300/[0.08] text-rose-200",
  OnHold: "border-amber-300/15 bg-amber-300/[0.08] text-amber-200",
  Planned: "border-violet-300/15 bg-violet-300/[0.08] text-violet-200",
  Draft: "border-white/10 bg-white/[0.05] text-muted-foreground",
  Prospect: "border-violet-300/15 bg-violet-300/[0.08] text-violet-200",
  Inactive: "border-white/10 bg-white/[0.04] text-muted-foreground",
  Void: "border-white/10 bg-white/[0.04] text-muted-foreground",
  Low: "border-white/10 bg-white/[0.04] text-muted-foreground",
  Medium: "border-sky-300/15 bg-sky-300/[0.08] text-sky-200",
  High: "border-amber-300/15 bg-amber-300/[0.08] text-amber-200",
  Urgent: "border-rose-300/15 bg-rose-300/[0.08] text-rose-200",
};

interface BadgeProps extends HTMLAttributes<HTMLSpanElement> {
  value: string;
  dot?: boolean;
}

export function Badge({ className, dot = false, value, ...props }: BadgeProps) {
  const tone = statusColors[value] ?? statusColors.Draft;
  return (
    <span
      className={cn(
        "inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-[10px] font-medium leading-none tracking-[0.02em]",
        tone,
        className,
      )}
      {...props}
    >
      {dot && <span className="size-1.5 rounded-full bg-current" />}
      {value.replace(/([a-z])([A-Z])/g, "$1 $2")}
    </span>
  );
}
