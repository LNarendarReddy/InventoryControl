import * as React from "react"
import { cva, type VariantProps } from "class-variance-authority"
import { cn } from "cn"
import { Loader2 } from "lucide-react"
import { Slot } from "radix-ui"

const buttonVariants = cva(
  "relative inline-flex shrink-0 items-center justify-center gap-2 rounded-md text-sm font-semibold whitespace-nowrap transition-colors disabled:pointer-events-none disabled:text-disabled-foreground aria-invalid:border-destructive [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
  {
    variants: {
      variant: {
        default: "bg-primary text-primary-foreground hover:bg-primary-hover active:bg-primary-pressed disabled:bg-disabled",
        destructive:
          "bg-destructive text-primary-foreground hover:bg-destructive/90 disabled:bg-disabled",
        outline:
          "border border-input bg-card hover:bg-accent disabled:border-border disabled:bg-disabled aria-pressed:border-ring aria-pressed:bg-selected aria-pressed:text-selected-foreground aria-pressed:hover:bg-selected-hover",
        "outline-primary":
          "border border-ring bg-card text-link hover:bg-accent disabled:border-border disabled:bg-disabled aria-expanded:bg-selected aria-expanded:text-selected-foreground",
        secondary:
          "bg-secondary hover:bg-accent disabled:bg-disabled",
        ghost:
          "hover:bg-accent",
        link: "text-link underline-offset-4 hover:underline",
      },
      size: {
        default: "h-9 px-3 max-md:h-11",
        xs: "h-7 gap-1 rounded-sm px-2 text-xs [&_svg:not([class*='size-'])]:size-3",
        sm: "h-9 px-3 max-md:h-11",
        lg: "h-11 px-6",
        icon: "size-9 max-md:size-11",
        "icon-xs": "size-6 rounded-sm [&_svg:not([class*='size-'])]:size-3.5",
        "icon-sm": "size-9 max-md:size-11",
        "icon-lg": "size-11",
      },
    },
    defaultVariants: {
      variant: "default",
      size: "default",
    },
  }
)

function Button({
  className,
  variant = "default",
  size = "default",
  asChild = false,
  busy,
  disabled,
  children,
  ...props
}: React.ComponentProps<"button"> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean
    /** Shows a spinner instead of the label. The button keeps its width. */
    busy?: boolean
  }) {
  const Comp = asChild ? Slot.Root : "button"

  return (
    <Comp
      data-slot="button"
      data-variant={variant}
      data-size={size}
      aria-busy={busy || undefined}
      disabled={disabled || busy}
      className={cn(buttonVariants({ variant, size, className }), busy && "disabled:text-transparent")}
      {...props}
    >
      {busy ? <>{children}<Loader2 className="absolute animate-spin text-disabled-foreground" aria-hidden /></> : children}
    </Comp>
  )
}

export { Button, buttonVariants }
