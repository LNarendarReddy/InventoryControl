import { lazy, type ComponentType, type LazyExoticComponent } from 'react'

/**
 * Modules that exist on the web. The API returns the modules a user may see. Those missing here are
 * shown in the header but cannot be opened yet. To add one, create src/modules/<id> and list it here.
 */
export const webModules: Record<string, LazyExoticComponent<ComponentType>> = {
  operations: lazy(() => import('@/modules/other-modules').then((file) => ({ default: file.Operations }))),
  dashboard: lazy(() => import('@/modules/dashboard/DashboardModule')),
  reports: lazy(() => import('@/modules/reports/ReportsModule')),
  offers: lazy(() => import('@/modules/other-modules').then((file) => ({ default: file.Offers }))),
  admin: lazy(() => import('@/modules/admin/AdminModule')),
  'item-extras': lazy(() => import('@/modules/other-modules').then((file) => ({ default: file.ItemExtras }))),
  'user-access': lazy(() => import('@/modules/user-access/UserAccessModule')),
}
