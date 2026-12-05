import { Alert, Button, Center, Group, Loader, Stack, Text, Title } from '@mantine/core'
import { showNotification } from '@mantine/notifications'
import { mdiAlertCircleOutline, mdiCheck, mdiClose, mdiShieldAccountOutline } from '@mdi/js'
import { Icon } from '@mdi/react'
import { FC, useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate, useSearchParams } from 'react-router'
import { AccountView } from '@Components/AccountView'
import { handleAxiosError } from '@Utils/ApiHelper'
import { usePageTitle } from '@Hooks/usePageTitle'
import { useUser } from '@Hooks/useUser'
import api, { RequestResponse } from '@Api'
import misc from '@Styles/Misc.module.css'

interface SsoEntryStatus {
  pending: boolean
  expiresAt?: number | null
  deviceId?: string | null
}

interface SsoLoginResult {
  userId: string
  userName?: string | null
  displayName?: string | null
  seatNo?: string | null
  contestId?: string | null
  created: boolean
}

const SSO_ENTRY_STATUS = '/sso/status'
const SSO_EXCHANGE = '/sso/exchange'

const SsoEntry: FC = () => {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const params = useSearchParams()[0]
  const { mutate } = useUser()

  const [status, setStatus] = useState<SsoEntryStatus | null>(null)
  const [loading, setLoading] = useState(false)
  const [done, setDone] = useState<SsoLoginResult | null>(null)

  const failedReason = params.get('reason')

  usePageTitle(t('account.sso.title'))

  useEffect(() => {
    if (failedReason) return
    let cancelled = false

    api
      .request<SsoEntryStatus, RequestResponse>({ path: SSO_ENTRY_STATUS, method: 'GET', format: 'json' })
      .then((res) => {
        if (!cancelled) setStatus(res.data)
      })
      .catch(() => {
        if (!cancelled) setStatus({ pending: false })
      })

    return () => {
      cancelled = true
    }
  }, [failedReason])

  const onConfirm = async () => {
    setLoading(true)
    try {
      const res = await api.request<SsoLoginResult, RequestResponse>({
        path: SSO_EXCHANGE,
        method: 'POST',
        format: 'json',
      })
      setDone(res.data)
      await mutate()
      showNotification({
        color: 'teal',
        message: t('account.sso.success'),
        icon: <Icon path={mdiCheck} size={1} />,
      })
      setTimeout(() => navigate('/', { replace: true }), 800)
    } catch (err) {
      showNotification({
        color: 'red',
        title: t('account.sso.failed'),
        message: await handleAxiosError(err),
        icon: <Icon path={mdiClose} size={1} />,
      })
    } finally {
      setLoading(false)
    }
  }

  const reasonText = (() => {
    switch (failedReason) {
      case 'not_configured':
        return t('account.sso.not_configured')
      case 'missing_parameters':
        return t('account.sso.missing_parameters')
      default:
        return null
    }
  })()

  if (reasonText) {
    return (
      <AccountView>
        <Stack align="center" gap="sm" w="100%">
          <Icon path={mdiAlertCircleOutline} size={2} color="var(--mantine-color-red-6)" />
          <Title order={4}>{t('account.sso.failed')}</Title>
          <Text size="sm" c="dimmed" ta="center" className={misc.wordBreakAll}>
            {reasonText}
          </Text>
          <Button variant="outline" onClick={() => navigate('/account/login')}>
            {t('account.sso.back_to_login')}
          </Button>
        </Stack>
      </AccountView>
    )
  }

  if (status === null) {
    return (
      <AccountView>
        <Center h="40vh">
          <Loader />
        </Center>
      </AccountView>
    )
  }

  if (!status.pending) {
    return (
      <AccountView>
        <Stack align="center" gap="sm" w="100%">
          <Icon path={mdiAlertCircleOutline} size={2} color="var(--mantine-color-orange-6)" />
          <Title order={4}>{t('account.sso.expired')}</Title>
          <Text size="sm" c="dimmed" ta="center">
            {t('account.sso.expired_hint')}
          </Text>
          <Button variant="outline" onClick={() => navigate('/account/login')}>
            {t('account.sso.back_to_login')}
          </Button>
        </Stack>
      </AccountView>
    )
  }

  return (
    <AccountView>
      <Stack align="center" gap="sm" w="100%">
        <Icon path={mdiShieldAccountOutline} size={2.4} color="var(--mantine-color-blue-5)" />
        <Title order={4}>{t('account.sso.title')}</Title>
        <Text size="sm" c="dimmed" ta="center">
          {t('account.sso.description')}
        </Text>
        {status.deviceId && (
          <Text size="xs" c="dimmed" ff="monospace" className={misc.wordBreakAll}>
            {status.deviceId}
          </Text>
        )}
        {done ? (
          <Alert color="teal" w="100%" icon={<Icon path={mdiCheck} size={1} />}>
            {done.displayName ?? done.userName}
          </Alert>
        ) : (
          <Group grow w="100%">
            <Button variant="outline" onClick={() => navigate('/account/login')}>
              {t('common.modal.cancel')}
            </Button>
            <Button loading={loading} onClick={onConfirm}>
              {t('account.sso.confirm')}
            </Button>
          </Group>
        )}
      </Stack>
    </AccountView>
  )
}

export default SsoEntry
