-- Rerunnable SQLite migration for the local connected messaging cache only.
-- Do not guess ownership of items left behind by a previously disconnected client.
CREATE TABLE IF NOT EXISTS connected_outbox_owners (
  long_id TEXT PRIMARY KEY,
  user_id TEXT NOT NULL
);
INSERT OR IGNORE INTO connected_outbox_owners(long_id,user_id)
  SELECT q.long_id,CASE WHEN a.state='connected' THEN a.user_id ELSE '' END
  FROM connected_outbox q CROSS JOIN connected_account a
  WHERE a.id=1 AND q.status<>'sent';
CREATE TRIGGER IF NOT EXISTS connected_outbox_owner AFTER INSERT ON connected_outbox
BEGIN
  INSERT INTO connected_outbox_owners(long_id,user_id)
    VALUES(NEW.long_id,(SELECT user_id FROM connected_account WHERE id=1 AND state='connected' AND user_id<>''));
END;
CREATE VIEW IF NOT EXISTS connected_active_outbox AS
  SELECT q.* FROM connected_outbox q
  JOIN connected_outbox_owners o ON o.long_id=q.long_id
  JOIN connected_account a ON a.id=1 AND a.user_id=o.user_id
  WHERE a.state='connected' AND a.user_id<>'';
