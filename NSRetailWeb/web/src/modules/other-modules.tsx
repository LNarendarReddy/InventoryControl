import { ModulePage } from '@/components/ModulePage'

// Modules whose screens are not on the web yet. Their menu shows what is coming. When the first screen of one is made,
// the module gets its own folder, as user-access.
export const Operations = () => <ModulePage moduleId="operations" title="Operations" opensFirst />
export const Offers = () => <ModulePage moduleId="offers" title="Offer & Deals" opensFirst />
export const ItemExtras = () => <ModulePage moduleId="item-extras" title="Item Extras" opensFirst />
