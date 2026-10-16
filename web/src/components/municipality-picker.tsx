"use client";

import { useState } from "react";
import { CheckIcon, ChevronsUpDownIcon } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
} from "@/components/ui/command";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import type { SearchTexts } from "@/i18n/dictionaries";
import type { Municipality } from "@/lib/api";
import { formatName } from "@/lib/format";
import { cn } from "@/lib/utils";

type Props = {
  municipalities: Municipality[];
  value: Municipality | null;
  onChange: (municipality: Municipality) => void;
  disabled?: boolean;
  text: SearchTexts["form"];
};

/** A searchable dropdown of all municipalities: type "berg" to find Bergen. */
export function MunicipalityPicker({ municipalities, value, onChange, disabled, text }: Props) {
  const [open, setOpen] = useState(false);

  return (
    <Popover open={open} onOpenChange={setOpen}>
      {/* Base UI: "render" makes the trigger look and behave like our Button. */}
      <PopoverTrigger
        render={<Button variant="outline" className="w-full justify-between font-normal" />}
        disabled={disabled}
      >
        {value ? `${formatName(value.name)} (${value.number})` : text.chooseMunicipality}
        <ChevronsUpDownIcon className="opacity-50" />
      </PopoverTrigger>
      <PopoverContent className="w-(--anchor-width) p-0" align="start">
        <Command>
          <CommandInput placeholder={text.searchMunicipality} />
          <CommandList>
            <CommandEmpty>{text.noMunicipality}</CommandEmpty>
            <CommandGroup>
              {municipalities.map((municipality) => (
                <CommandItem
                  key={municipality.number}
                  // What the search box matches against: both the name and the number.
                  value={`${municipality.name} ${municipality.number}`}
                  onSelect={() => {
                    onChange(municipality);
                    setOpen(false);
                  }}
                >
                  <CheckIcon
                    className={cn(value?.number === municipality.number ? "opacity-100" : "opacity-0")}
                  />
                  {formatName(municipality.name)}
                  <span className="ml-auto text-xs text-muted-foreground">{municipality.number}</span>
                </CommandItem>
              ))}
            </CommandGroup>
          </CommandList>
        </Command>
      </PopoverContent>
    </Popover>
  );
}
