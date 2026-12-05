import { Alert, Badge, Code, Group, Paper, ScrollArea, Stack, Switch, Table, Text } from '@mantine/core'
import { showNotification } from '@mantine/notifications'
import { mdiAlertCircleOutline, mdiCheck, mdiClose, mdiPuzzleOutline } from '@mdi/js'
import { Icon } from '@mdi/react'
import { FC, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { AdminPage } from '@Components/admin/AdminPage'
import { handleAxiosError } from '@Utils/ApiHelper'
import { pluginApi, PluginInfoModel } from '@ApiPlugins'
import misc from '@Styles/Misc.module.css'
import tableClasses from '@Styles/Table.module.css'
import cx from 'clsx'

const Plugins: FC = () => {
  const { data: plugins, mutate, isLoading } = pluginApi.useAdminPlugins()
  const { t } = useTranslation()
  const [toggling, setToggling] = useState<string | null>(null)

  const setEnabled = async (plugin: PluginInfoModel, enabled: boolean) => {
    setToggling(plugin.id)
    try {
      await pluginApi.adminUpdatePlugin(plugin.id, enabled)
      await mutate()
      showNotification({
        color: 'teal',
        message: t(enabled ? 'admin.plugins.notification.enabled' : 'admin.plugins.notification.disabled'),
        icon: <Icon path={mdiCheck} size={1} />,
      })
    } catch (err) {
      showNotification({
        color: 'red',
        title: t('admin.plugins.notification.failed'),
        message: await handleAxiosError(err),
        icon: <Icon path={mdiClose} size={1} />,
      })
    } finally {
      setToggling(null)
    }
  }

  const rows = (plugins ?? []).map((plugin) => (
    <Table.Tr key={plugin.id}>
      <Table.Td>
        <Stack gap={2}>
          <Group gap="xs" wrap="nowrap">
            <Text fw={600} size="sm">
              {plugin.name}
            </Text>
            <Code>{plugin.id}</Code>
          </Group>
          {plugin.description && (
            <Text size="xs" c="dimmed">
              {plugin.description}
            </Text>
          )}
          {plugin.error && (
            <Text size="xs" c="red" className={misc.wordBreakAll}>
              {t('admin.plugins.error')}: {plugin.error}
            </Text>
          )}
        </Stack>
      </Table.Td>
      <Table.Td>
        <Text size="sm" ff="monospace">
          {plugin.version}
        </Text>
      </Table.Td>
      <Table.Td>
        <Text size="sm">{plugin.author || '-'}</Text>
      </Table.Td>
      <Table.Td>
        <Group gap={4} wrap="wrap">
          <Badge size="sm" color={plugin.loaded ? 'teal' : 'red'}>
            {plugin.loaded ? t('admin.plugins.loaded') : t('admin.plugins.not_loaded')}
          </Badge>
          <Badge size="sm" color={plugin.servicesRegistered ? 'blue' : 'gray'} variant="light">
            {plugin.servicesRegistered
              ? t('admin.plugins.services_registered')
              : t('admin.plugins.services_not_registered')}
          </Badge>
        </Group>
      </Table.Td>
      <Table.Td>
        <Switch
          checked={plugin.enabled}
          disabled={!plugin.loaded || toggling === plugin.id}
          onChange={(event) => setEnabled(plugin, event.currentTarget.checked)}
        />
      </Table.Td>
    </Table.Tr>
  ))

  return (
    <AdminPage isLoading={isLoading && !plugins}>
      <Stack w="100%" gap="md">
        <Alert color="blue" icon={<Icon path={mdiPuzzleOutline} size={1} />}>
          {t('admin.plugins.restart_hint')}
        </Alert>
        {!plugins?.length && (
          <Alert color="gray" icon={<Icon path={mdiAlertCircleOutline} size={1} />}>
            {t('admin.plugins.empty')}
          </Alert>
        )}
        <Paper shadow="md" p="md" w="100%">
          <ScrollArea offsetScrollbars scrollbarSize={4}>
            <Table className={cx(tableClasses.table, tableClasses.fixed)}>
              <Table.Thead>
                <Table.Tr>
                  <Table.Th w="40%">{t('admin.plugins.name')}</Table.Th>
                  <Table.Th w="8rem">{t('admin.plugins.version')}</Table.Th>
                  <Table.Th w="10rem">{t('admin.plugins.author')}</Table.Th>
                  <Table.Th w="14rem">{t('admin.plugins.status')}</Table.Th>
                  <Table.Th w="6rem">{t('admin.plugins.enabled')}</Table.Th>
                </Table.Tr>
              </Table.Thead>
              <Table.Tbody>{rows}</Table.Tbody>
            </Table>
          </ScrollArea>
        </Paper>
      </Stack>
    </AdminPage>
  )
}

export default Plugins
