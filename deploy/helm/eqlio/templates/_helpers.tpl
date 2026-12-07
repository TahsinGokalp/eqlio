{{- define "eqlio.name" -}}
{{- default .Chart.Name .Values.nameOverride | trunc 63 | trimSuffix "-" }}
{{- end }}

{{- define "eqlio.fullname" -}}
{{- if .Values.fullnameOverride }}
{{- .Values.fullnameOverride | trunc 63 | trimSuffix "-" }}
{{- else }}
{{- $name := default .Chart.Name .Values.nameOverride }}
{{- if contains $name .Release.Name }}
{{- .Release.Name | trunc 63 | trimSuffix "-" }}
{{- else }}
{{- printf "%s-%s" .Release.Name $name | trunc 63 | trimSuffix "-" }}
{{- end }}
{{- end }}
{{- end }}

{{- define "eqlio.labels" -}}
helm.sh/chart: {{ printf "%s-%s" .Chart.Name .Chart.Version | replace "+" "_" }}
{{ include "eqlio.selectorLabels" . }}
app.kubernetes.io/version: {{ .Chart.AppVersion | quote }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
{{- end }}

{{- define "eqlio.selectorLabels" -}}
app.kubernetes.io/name: {{ include "eqlio.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end }}

{{/* Selector labels of one component: api, worker, migrate or postgresql. */}}
{{- define "eqlio.componentLabels" -}}
{{ include "eqlio.selectorLabels" .root }}
app.kubernetes.io/component: {{ .component }}
{{- end }}

{{- define "eqlio.serviceAccountName" -}}
{{- if .Values.serviceAccount.create }}
{{- default (include "eqlio.fullname" .) .Values.serviceAccount.name }}
{{- else }}
{{- default "default" .Values.serviceAccount.name }}
{{- end }}
{{- end }}

{{- define "eqlio.apiImage" -}}
{{ .Values.image.api.repository }}:{{ .Values.image.api.tag | default .Chart.AppVersion }}
{{- end }}

{{- define "eqlio.workerImage" -}}
{{ .Values.image.worker.repository }}:{{ .Values.image.worker.tag | default .Chart.AppVersion }}
{{- end }}

{{/* Whether every pod can mount the volumes on any node. */}}
{{- define "eqlio.sharedVolumes" -}}
{{- if or .Values.persistence.shared (eq .Values.persistence.accessMode "ReadWriteMany") }}true{{ else }}false{{ end }}
{{- end }}

{{- define "eqlio.claimName" -}}
{{- $volume := index .root.Values.persistence .key }}
{{- $volume.existingClaim | default (printf "%s-%s" (include "eqlio.fullname" .root) .name) }}
{{- end }}

{{- define "eqlio.databaseHost" -}}
{{- if .Values.postgresql.enabled }}{{ include "eqlio.fullname" . }}-postgresql{{ else }}{{ .Values.database.host }}{{ end }}
{{- end }}

{{- define "eqlio.databaseSecretName" -}}
{{- .Values.database.existingSecret | default (printf "%s-database" (include "eqlio.fullname" .)) }}
{{- end }}

{{- define "eqlio.databaseSecretKey" -}}
{{- if .Values.database.existingSecret }}{{ .Values.database.existingSecretPasswordKey }}{{ else }}password{{ end }}
{{- end }}

{{/* Stops the render with a clear message for settings that cannot work. */}}
{{- define "eqlio.validate" -}}
{{- $connectionSecret := .Values.database.connectionStringSecret.name }}
{{- if and (not .Values.postgresql.enabled) (not $connectionSecret) (not .Values.database.host) }}
{{- fail "Set database.host to your PostgreSQL server (or database.connectionStringSecret.name, or postgresql.enabled=true for a trial). See docs/install.md#kubernetes." }}
{{- end }}
{{- if and (not $connectionSecret) (not .Values.database.password) (not .Values.database.existingSecret) }}
{{- fail "Set database.existingSecret (or database.password). Eqlio has no default database password." }}
{{- end }}
{{- if and .Values.postgresql.enabled $connectionSecret }}
{{- fail "database.connectionStringSecret cannot be used with postgresql.enabled; the embedded database takes its password from database.existingSecret or database.password." }}
{{- end }}
{{- if and (gt (int .Values.api.replicaCount) 1) (ne (include "eqlio.sharedVolumes" .) "true") }}
{{- fail (printf "api.replicaCount is %d, but the volumes are not shared. Every API copy must see the same storage and key rings: set persistence.accessMode=ReadWriteMany (or persistence.shared=true for existing shared claims). See docs/install.md#several-api-copies." (int .Values.api.replicaCount)) }}
{{- end }}
{{- if and (gt (int .Values.api.replicaCount) 1) (not .Values.migrations.job) }}
{{- fail "api.replicaCount is more than 1, so the migrations must run once in a job: set migrations.job=true." }}
{{- end }}
{{- end }}

{{/* Environment shared by the API, the worker and the migrate job. */}}
{{- define "eqlio.commonEnv" -}}
{{- if .Values.database.connectionStringSecret.name }}
- name: ConnectionStrings__Default
  valueFrom:
    secretKeyRef:
      name: {{ .Values.database.connectionStringSecret.name }}
      key: {{ .Values.database.connectionStringSecret.key }}
{{- else }}
- name: ConnectionStrings__Default
  value: {{ printf "Host=%s;Port=%d;Database=%s;Username=%s%s" (include "eqlio.databaseHost" .) (int .Values.database.port) .Values.database.name .Values.database.username (ternary (printf ";SSL Mode=%s" .Values.database.sslMode) "" (ne .Values.database.sslMode "")) | quote }}
# Npgsql reads the password from here, so it needs no escaping in the connection string.
- name: PGPASSWORD
  valueFrom:
    secretKeyRef:
      name: {{ include "eqlio.databaseSecretName" . }}
      key: {{ include "eqlio.databaseSecretKey" . }}
{{- end }}
- name: Scanner__AllowedPrivateTargets
  value: {{ .Values.allowedPrivateTargets | quote }}
- name: HTTP_PROXY
  value: {{ .Values.outboundProxy.http | quote }}
- name: HTTPS_PROXY
  value: {{ .Values.outboundProxy.https | quote }}
- name: NO_PROXY
  value: {{ .Values.outboundProxy.noProxy | quote }}
- name: Database__MigrationWaitSeconds
  value: {{ .Values.migrations.waitSeconds | quote }}
{{- if .Values.keyRingCertificate.existingSecret }}
- name: DataProtection__CertificatePath
  value: /app/key-ring-certificate/{{ .Values.keyRingCertificate.certificateKey }}
- name: DataProtection__CertificatePassword
  valueFrom:
    secretKeyRef:
      name: {{ .Values.keyRingCertificate.existingSecret }}
      key: {{ .Values.keyRingCertificate.passwordKey }}
{{- if .Values.keyRingCertificate.previousSecret }}
- name: DataProtection__PreviousCertificates__0__Path
  value: /app/previous-key-ring-certificate/{{ .Values.keyRingCertificate.certificateKey }}
- name: DataProtection__PreviousCertificates__0__Password
  valueFrom:
    secretKeyRef:
      name: {{ .Values.keyRingCertificate.previousSecret }}
      key: {{ .Values.keyRingCertificate.passwordKey }}
{{- end }}
{{- end }}
{{- with .Values.extraEnv }}
{{ toYaml . }}
{{- end }}
{{- end }}

{{/* Volumes and mounts of the key ring certificates. */}}
{{- define "eqlio.certificateVolumes" -}}
{{- if .Values.keyRingCertificate.existingSecret }}
- name: key-ring-certificate
  secret:
    secretName: {{ .Values.keyRingCertificate.existingSecret }}
    items:
      - key: {{ .Values.keyRingCertificate.certificateKey }}
        path: {{ .Values.keyRingCertificate.certificateKey }}
{{- if .Values.keyRingCertificate.previousSecret }}
- name: previous-key-ring-certificate
  secret:
    secretName: {{ .Values.keyRingCertificate.previousSecret }}
    items:
      - key: {{ .Values.keyRingCertificate.certificateKey }}
        path: {{ .Values.keyRingCertificate.certificateKey }}
{{- end }}
{{- end }}
{{- end }}

{{- define "eqlio.certificateMounts" -}}
{{- if .Values.keyRingCertificate.existingSecret }}
- name: key-ring-certificate
  mountPath: /app/key-ring-certificate
  readOnly: true
{{- if .Values.keyRingCertificate.previousSecret }}
- name: previous-key-ring-certificate
  mountPath: /app/previous-key-ring-certificate
  readOnly: true
{{- end }}
{{- end }}
{{- end }}

{{/* Egress rules for DNS and the database, for the network policies. */}}
{{- define "eqlio.dnsAndDatabaseEgress" -}}
- to:
    - namespaceSelector: {}
      podSelector:
        matchLabels:
          k8s-app: kube-dns
  ports:
    - port: 53
      protocol: UDP
    - port: 53
      protocol: TCP
{{- if .Values.postgresql.enabled }}
- to:
    - podSelector:
        matchLabels:
          {{- include "eqlio.componentLabels" (dict "root" . "component" "postgresql") | nindent 10 }}
  ports:
    - port: 5432
      protocol: TCP
{{- end }}
{{- with .Values.networkPolicy.databaseCidrs }}
- to:
    {{- range . }}
    - ipBlock:
        cidr: {{ . }}
    {{- end }}
  ports:
    - port: {{ $.Values.database.port }}
      protocol: TCP
{{- end }}
{{- end }}
