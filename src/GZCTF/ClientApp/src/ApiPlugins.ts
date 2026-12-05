import useSWR, { SWRConfiguration } from 'swr'
import api, { ContentType, RequestResponse } from '@Api'

export interface PluginInfoModel {
  id: string
  name: string
  version: string
  author?: string | null
  description?: string | null
  projectUrl?: string | null
  enabled: boolean
  loaded: boolean
  servicesRegistered: boolean
  error?: string | null
  directory?: string | null
}

export interface PluginToggleModel {
  enabled: boolean
}

const PLUGIN_PATH = '/api/admin/plugins'

export const pluginApi = {
  adminPlugins: (params: Record<string, unknown> = {}) =>
    api.request<PluginInfoModel[], RequestResponse>({
      path: PLUGIN_PATH,
      method: 'GET',
      format: 'json',
      ...params,
    }),

  useAdminPlugins: (options?: SWRConfiguration, doFetch: boolean = true) =>
    useSWR<PluginInfoModel[], RequestResponse>(doFetch ? PLUGIN_PATH : null, options),

  adminUpdatePlugin: (id: string, enabled: boolean) =>
    api.request<PluginInfoModel, RequestResponse>({
      path: `${PLUGIN_PATH}/${encodeURIComponent(id)}`,
      method: 'PUT',
      body: { enabled } satisfies PluginToggleModel,
      type: ContentType.Json,
      format: 'json',
    }),
}
