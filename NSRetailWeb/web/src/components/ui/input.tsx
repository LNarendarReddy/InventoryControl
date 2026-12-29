import * as React from "react"
import { cn } from "cn"
import { fieldClass } from "./field"

function Input({ className, type, ...props }: React.ComponentProps<"input">) {
  return (
    <input
      type={type}
      data-slot="input"
      className={cn(
        fieldClass,
        "w-full px-3 py-1 text-base selection:bg-primary selection:text-primary-foreground placeholder:text-muted-foreground md:text-sm",
        className
      )}
      {...props}
    />
  )
}

export { Input }
