-- 手动创建 Wolverine 的持久化表
-- 这些表通常由 Wolverine 在首次运行时自动创建

-- 创建 Wolverine 的收件箱表
CREATE TABLE IF NOT EXISTS "wolverine_incoming_messages" (
    "id" UUID PRIMARY KEY,
    "message_id" UUID NOT NULL,
    "message_type" TEXT NOT NULL,
    "message_body" JSONB NOT NULL,
    "source_message_type" TEXT NOT NULL,
    "destination_address" TEXT NOT NULL,
    "source_message_type" TEXT NOT NULL,
    "parent_id" UUID,
    "child_id" UUID,
    "correlation_id" UUID,
    "saga_id" UUID,
    "source_type" TEXT NOT NULL,
    "destination_address" TEXT NOT NULL,
    "message_type" TEXT NOT NULL,
    "headers" JSONB NOT NULL,
    "scheduled_time" TIMESTAMP WITH TIME ZONE,
    "source_address" TEXT NOT NULL,
    "destination_address" TEXT NOT NULL,
    "message_type" TEXT NOT NULL,
    "message_body" JSONB NOT NULL,
    "message_type" TEXT NOT NULL,
    "saga_type" TEXT NOT NULL,
    "correlation_id" UUID,
    "child_id" UUID,
    "enqueued_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    "started_at" TIMESTAMP WITH TIME ZONE,
    "completed_at" TIMESTAMP WITH TIME ZONE,
    "paused_at" TIMESTAMP WITH TIME ZONE,
    "failed_at" TIMESTAMP WITH TIME ZONE,
    "source_address" TEXT NOT NULL,
    "destination_address" TEXT NOT NULL,
    "message_type" TEXT NOT NULL,
    "message_body" JSONB NOT NULL,
    "message_type" TEXT NOT NULL,
    "saga_type" TEXT NOT NULL,
    "correlation_id" UUID,
    "child_id" UUID,
    "enqueued_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    "started_at" TIMESTAMP WITH TIME ZONE,
    "completed_at" TIMESTAMP WITH TIME ZONE,
    "paused_at" TIMESTAMP WITH TIME ZONE,
    "failed_at" TIMESTAMP WITH TIME ZONE,
    "last_error" JSONB,
    "exception_text" TEXT,
    "exception_type" TEXT,
    "exception_message" JSONB,
    "execution_time" INTERVAL,
    "execution_id" UUID,
    "metrics" JSONB,
    "tags" JSONB,
    "last_executed_at" TIMESTAMP WITH TIME ZONE,
    "next_retry_at" TIMESTAMP WITH TIME ZONE,
    "next_attempt_count" INTEGER DEFAULT 0,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- 创建任务调度表
CREATE TABLE IF NOT EXISTS "wolverine_scheduled_jobs" (
    "id" UUID PRIMARY KEY,
    "owner_id" UUID,
    "tenant_id" TEXT,
    "job_name" TEXT NOT NULL,
    "description" TEXT,
    "cron_expression" TEXT NOT NULL,
    "saga_type" TEXT NOT NULL,
    "status" INTEGER,
    "options" JSONB,
    "lock_key" VARCHAR(255) NOT NULL,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    "enqueued_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    "started_at" TIMESTAMP WITH TIME ZONE,
    "completed_at" TIMESTAMP WITH TIME ZONE,
    "failed_at" TIMESTAMP WITH TIME ZONE,
    "last_error" JSONB,
    "exception_type" TEXT,
    "exception_message" JSONB,
    "execution_time" INTERVAL,
    "execution_id" UUID,
    "metrics" JSONB,
    "tags" JSONB,
    "last_executed_at" TIMESTAMP WITH TIME ZONE,
    "next_retry_at" TIMESTAMP WITH TIME ZONE,
    "next_attempt_count" INTEGER DEFAULT 0,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- 创建 Saga 表
CREATE TABLE IF NOT EXISTS "wolverine_sagas" (
    "id" UUID PRIMARY KEY,
    "state_name" TEXT NOT NULL,
    "state_type" TEXT,
    "initiated_at" TIMESTAMP WITH TIME ZONE,
    "completed_at" TIMESTAMP WITH TIME ZONE,
    "failed_at" TIMESTAMP WITH TIME ZONE,
    "message_type" TEXT,
    "message_id" UUID,
    "correlation_id" UUID,
    "saga_id" UUID,
    "state_data" JSONB,
    "lock_key" VARCHAR(255) NOT NULL,
    "created_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- 添加注释
COMMENT ON TABLE wolverine_persisted_outgoing_messages IS 'Wolverine outgoing messages queue - stores messages before processing';
COMMENT ON TABLE wolverine_persisted_outgoing_messages IS 'Wolverine scheduled jobs - tracks background jobs and recurring tasks';
COMMENT ON TABLE wolverine_sagas IS 'Wolverine saga persistence - tracks saga state for long-running processes';
COMMENT ON TABLE wolverine_incoming_messages IS 'Wolverine incoming messages queue - stores messages for processing';
COMMENT ON TABLE wolverine_command_bus IS 'Wolverine command bus - handles outgoing commands and command execution';
COMMENT ON TABLE wolverine_event_stream IS 'Wolverine event stream - stores event data for time-series analysis';

-- 启用约束
ALTER TABLE "wolverine_incoming_messages"
    ADD CONSTRAINT "fk_wolverine_incoming_messages_message_id"
        FOREIGN KEY ("message_id")
        REFERENCES "wolverine_incoming_messages"("id")
        ON DELETE CASCADE;

ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD CONSTRAINT "fk_wolverine_persisted_outgoing_messages_message_id"
        FOREIGN KEY ("message_id")
        REFERENCES "wolverine_persisted_outgoing_messages"("id")
        ON DELETE CASCADE;

-- 添加必要的约束
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD CONSTRAINT "unique_destination_address" UNIQUE ("destination_address");

ALTER TABLE "wolverine_sagas"
    ADD CONSTRAINT "fk_wolverine_sagas_message_id"
        FOREIGN KEY ("message_id")
        REFERENCES "wolverine_sagas"("id")
        ON DELETE CASCADE;

ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD CONSTRAINT "unique_source_message_type" UNIQUE ("source_message_type");

-- 创建 Sag 状态枚举类型
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "status" INTEGER;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "state_name" TEXT;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "initiated_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "completed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "failed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "last_error" JSONB;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "exception_type" TEXT;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "exception_message" JSONB;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "execution_time" INTERVAL;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "execution_id" UUID;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "metrics" JSONB;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "tags" JSONB;
ALTER TABLE "wolverine_persisted_outgoing_messages"
    ADD COLUMN "last_executed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();

ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "created_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "enqueued_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "started_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "completed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "failed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "last_error" JSONB;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "exception_type" TEXT;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "exception_message" JSONB;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "execution_time" INTERVAL;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "execution_id" UUID;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "metrics" JSONB;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "tags" JSONB;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "last_executed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "next_retry_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "created_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "lock_key" VARCHAR(255) NOT NULL;
ALTER TABLE "wolverine_scheduled_jobs"
    ADD COLUMN "options" JSONB;

ALTER TABLE "wolverine_sagas"
    ADD COLUMN "initiated_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "completed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "failed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "last_error" JSONB;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "exception_type" TEXT;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "exception_message" JSONB;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "execution_time" INTERVAL;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "execution_id" UUID;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "metrics" JSONB;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "tags" JSONB;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "last_executed_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "next_retry_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "created_at" TIMESTAMP WITH TIME ZONE DEFAULT NOW();
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "lock_key" VARCHAR(255) NOT NULL;
ALTER TABLE "wolverine_sagas"
    ADD COLUMN "options" JSONB;

-- 设置正确的状态值
INSERT INTO "wolverine_sagas" ("status")
VALUES
    (SELECT MIN("status"), 'NotStarted'),
    (SELECT MIN("status"), 'Processing'),
    (SELECT MIN("status"), 'Completed'),
    (SELECT MIN("status"), 'PartiallyCompleted'),
    (SELECT MIN("status"), 'Completed'),
    (SELECT MIN("status"), 'Cancelled'),
    (SELECT MIN("status"), 'Failed');