import { Slot } from "@radix-ui/react-slot";
import { cva, type VariantProps } from "class-variance-authority";
import { forwardRef, type ButtonHTMLAttributes } from "react";
import { cn } from "../../lib/utils";

const buttonStyles = cva(
  "inline-flex shrink-0 items-center justify-center gap-2 whitespace-nowrap rounded-lg text-sm font-medium transition-all duration-200 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-accent/70 focus-visible:ring-offset-2 focus-visible:ring-offset-canvas disabled:pointer-events-none disabled:opacity-45 active:translate-y-px",
  {
    variants: {
      variant: {
        primary: "bg-accent text-[#151020] shadow-[0_0_22px_hsl(var(--accent)/.14)] hover:bg-[#c1a7ff]",
        secondary: "border border-white/[0.09] bg-white/[0.045] text-foreground hover:border-white/[0.15] hover:bg-white/[0.08]",
        ghost: "text-muted-foreground hover:bg-white/[0.06] hover:text-foreground",
        danger: "border border-rose-400/20 bg-rose-400/10 text-rose-200 hover:bg-rose-400/15",
      },
      size: {
        sm: "h-8 px-3 text-xs",
        default: "h-10 px-4",
        lg: "h-11 px-5",
        icon: "size-10",
      },
    },
    defaultVariants: { variant: "primary", size: "default" },
  },
);

export interface ButtonProps
  extends ButtonHTMLAttributes<HTMLButtonElement>,
    VariantProps<typeof buttonStyles> {
  asChild?: boolean;
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(
  function Button({ asChild = false, className, size, variant, ...props }, ref) {
    const Component = asChild ? Slot : "button";
    return <Component ref={ref} className={cn(buttonStyles({ className, size, variant }))} {...props} />;
  },
);

Button.displayName = "Button";
